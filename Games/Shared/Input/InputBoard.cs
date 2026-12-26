using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// What input scopes work on: the board's zone views (through its ArcDriver), the HUD's buttons, hint and aim line,
/// the card details' gate, and the gestures the player makes. One per player input provider.
/// </summary>
public sealed class InputBoard
{
    readonly Dictionary<BoardButton, BoardButtonView> buttons = [];
    readonly List<InputScope> scopes = [];
    ArcDriver? driver;

    public InputBoard(ActivationGateSlot activations, IEnumerable<BoardButtonView> buttonViews, InputHintLabel? hint = null, AimIndicatorLayer? aimLine = null, SkillActivationArea? activationArea = null)
    {
        Activations = activations;
        ActivationArea = activationArea;
        if(activationArea is not null) activationArea.Dropped += card => Gestures.Publish(new CardDroppedToActivate(card, ZoneShowing(card)));
        Hint = hint;
        AimLine = aimLine;
        if(hint is not null) hint.Text = string.Empty;
        foreach(var view in buttonViews)
        {
            if(!buttons.TryAdd(view.Kind, view)) throw new InvalidOperationException($"Two HUD buttons are {view.Kind} ({buttons[view.Kind].Name} and {view.Name})");
            view.Available = false;
            view.Pressed += () => Gestures.Publish(new ButtonPressed(view.Kind));
        }
    }

    public TypedEventBus<IGesture> Gestures { get; } = new();
    public ActivationGateSlot Activations { get; }
    /// <summary>Where scopes say what they ask (InputScope.Hint); none in a HUD without one.</summary>
    public InputHintLabel? Hint { get; }
    /// <summary>Where the line of a drag from a zone is drawn (InputScope.Aim); none in a HUD without one.</summary>
    public AimIndicatorLayer? AimLine { get; }
    /// <summary>Where a card is let go to use it (InputScope.DropToActivate); none on a board without one.</summary>
    public SkillActivationArea? ActivationArea { get; }

    /// <summary>Starts taking the gestures on the board <paramref name="driver"/> shows.</summary>
    public void Attach(ArcDriver driver)
    {
        this.driver = driver;
        driver.Clicked += (view, card) =>
        {
            if(view.Space is not { } zone) return;
            if(card is null) Gestures.Publish(new ZoneClicked(zone));
            else Gestures.Publish(new CardClicked(card, zone));
        };
        driver.LongPressed += (view, card) =>
        {
            if(view.Space is { } zone && card is not null) Gestures.Publish(new CardLongPressed(card, zone));
        };
        driver.CardDropped += (view, card, choice, onto) =>
        {
            if(view.Space is { } zone) Gestures.Publish(new CardDropped(card, ZoneShowing(card), zone, choice, onto) { Count = Math.Max(1, CardDrag.Dropping.Count) });
        };
        driver.Swiped += (view, direction) =>
        {
            if(view.Space is { } zone) Gestures.Publish(new ZoneSwiped(zone, direction));
        };
        driver.Aiming += OnAiming;
    }

    public IZoneView ViewOf(ICardSpace zone) => Driver.ViewOf(zone);

    public bool Shows(ICardSpace zone) => Driver.Shows(zone);

    public BoardButtonView Button(BoardButton button) => buttons.TryGetValue(button, out var view)
        ? view
        : throw new InvalidOperationException($"The HUD has no {button} button: add a {nameof(BoardButtonView)} with Kind = {button}");

    public InputScope Scope() => new(this);

    /// <summary>
    /// Whether the innermost open scope takes <paramref name="gesture"/> (e.g. a tap that selects a circle shouldn't
    /// also open its card's details).
    /// </summary>
    public bool Takes(IGesture gesture) => Current?.Takes(gesture) == true;

    ArcDriver Driver => driver ?? throw new InvalidOperationException($"{nameof(InputBoard)} has no board yet ({nameof(Attach)})");

    // The innermost open scope decides what a gesture in progress (an aim) may do
    InputScope? Current => scopes.Count == 0 ? null : scopes[^1];
    internal void Enter(InputScope scope) => scopes.Add(scope);
    internal void Leave(InputScope scope) => scopes.Remove(scope);

    // The zone a dragged card is still shown in (where it was dragged from)
    private ICardSpace? ZoneShowing(CardBase card) => Driver.Views.FirstOrDefault(view => view.FindCardNode(card) is not null)?.Space;

    #region Aiming
    // Whether the drag in progress passed over the zone the scope aims through (InputScope.Aim's via)
    bool passedVia;
    // The zone the drag in progress would be let go on, and which of its cards in a zone of several, shown as targeted
    (IZoneView View, CardBase? Card)? targeted;

    // A drag from a zone, toward a target the current scope accepts: only once the pointer is over one does a line join
    // them and the target show it's targeted (SetTargeted); let go there, it's an Aimed. Let go anywhere else (nothing
    // targeted), nothing happens. Aiming through another zone (a boost): once the pointer passed over that zone, a
    // line joins the two, and a second one joins it to the target.
    private void OnAiming(IZoneView from, CardBase? card, AimStep step, Vector2 pointer)
    {
        if(from.Space is not { } fromZone || Current is not { } scope || !scope.CanAimFrom(fromZone, card))
        {
            HideAim();
            Target(null);
            return;
        }

        if(step == AimStep.Start) passedVia = false;
        var via = scope.ViaOf(fromZone);
        if(via is not null && !passedVia && UnderPointer.Contains((Control)ViewOf(via), pointer)) passedVia = true;
        bool aimingTargets = via is null || passedVia;

        var accepted = aimingTargets ? TargetsAt(fromZone, pointer, via).FirstOrDefault(target => scope.CanAim(fromZone, card, target)) : null;
        // A target with choices splits into them; between them, nothing is targeted
        var choices = accepted is null ? [] : scope.ChoicesOf(fromZone, accepted);
        DropChoice? choice = null;
        if(choices.Count > 0 && step is AimStep.Start or AimStep.Move or AimStep.End)
        {
            choice = AimLine?.ShowChoices(ControlOf(accepted!), choices, pointer);
            if(choice is null) accepted = null;
        }
        else AimLine?.HideChoices();
        var start = CenterOf(card is not null && from.FindCardNode(card) is { } node ? node : (Control)from);
        switch(step)
        {
            case AimStep.Start:
            case AimStep.Move:
                Target(accepted);
                var end = accepted is null ? (Vector2?)null : CenterOf(ControlOf(accepted));
                if(via is null)
                {
                    if(end is { } at) AimLine?.ShowLine(start, at);
                    else AimLine?.HideLine();
                }
                else if(!passedVia) AimLine?.HideLine();
                else
                {
                    var through = CenterOf((Control)ViewOf(via));
                    if(end is { } at) AimLine?.ShowLines((start, through), (through, at));
                    else AimLine?.ShowLine(start, through);
                }
                break;
            case AimStep.End:
                HideAim();
                Target(null);
                if(accepted is not null) Gestures.Publish(new Aimed(fromZone, accepted, via, choice, card));
                break;
            case AimStep.Cancel:
                HideAim();
                Target(null);
                break;
        }
    }

    private void HideAim()
    {
        AimLine?.HideLine();
        AimLine?.HideChoices();
    }

    private void Target(AimTarget? target)
    {
        (IZoneView View, CardBase? Card)? next = target switch
        {
            ZoneTarget zone => (ViewOf(zone.Zone), null),
            CardTarget card => (ViewOf(card.Zone), card.Card),
            _ => null,
        };
        if(next?.View.IsSame(targeted?.View) == true && next.Value.Card.IsSame(targeted!.Value.Card)) return;
        Mark(targeted, false);
        targeted = next;
        Mark(targeted, true);
    }

    private static void Mark((IZoneView View, CardBase? Card)? target, bool targeted)
    {
        if(target is not { } marked) return;
        if(marked.Card is null) marked.View.SetTargeted(targeted);
        else ((ITellsCardsApart)marked.View).SetTargeted(targeted ? marked.Card : null);
    }

    // What's under the pointer, the smallest first: a card of a zone of several, then its zone (not the ones aimed from or
    // through), else a play area
    private IEnumerable<AimTarget> TargetsAt(ICardSpace from, Vector2 pointer, ICardSpace? via)
    {
        var zone = Driver.Views
            .Where(view => view.Space is not null && !view.Space.IsSame(from) && !view.Space.IsSame(via) && UnderPointer.Contains((Control)view, pointer))
            .Select(view => view.Space!)
            .FirstOrDefault();
        if(zone is not null)
        {
            if(ViewOf(zone) is ITellsCardsApart several && several.CardAt(pointer) is { } card) yield return new CardTarget(card, zone);
            yield return new ZoneTarget(zone);
            yield break;
        }

        var area = Driver.AreaViews.FirstOrDefault(entry => UnderPointer.Contains(entry.Value, pointer)).Key;
        if(area is not null) yield return new AreaTarget(area);
    }

    private Control ControlOf(AimTarget target) => target switch
    {
        ZoneTarget zone => (Control)ViewOf(zone.Zone),
        CardTarget card => ViewOf(card.Zone).FindCardNode(card.Card) ?? (Control)ViewOf(card.Zone),
        AreaTarget area => Driver.AreaViews[area.Area],
        _ => throw new NotSupportedException($"Unknown aim target {target.GetType().Name}"),
    };

    private static Vector2 CenterOf(Control control) => control.GetGlobalTransform() * (control.Size / 2);
    #endregion
}
