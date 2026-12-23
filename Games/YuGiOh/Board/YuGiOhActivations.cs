using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Skills;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// Plays YuGiOh's activations and Xyz Summons on the board, in step with it (timings and poses: <see cref="YuGiOhPresentation"/>):
/// <list type="bullet">
/// <item>A card activated where it is (a trap just turned face up, a spell, a monster's effect): it rises with the
/// activation sound, and goes back down.</item>
/// <item>A card activated from the hand: it comes out of the hand to the middle of its player's field, turning face up if it
/// was hidden, rises, and stays up until it goes where the game sends it (e.g. the Graveyard, as a cost).</item>
/// <item>A spell played from the hand (<see cref="YuGiOhMoves.PlayFromHand"/>): it turns face up on its way over its zone,
/// rises there and goes down onto it; it isn't activated again in place.</item>
/// <item>An Xyz Summon (<see cref="YuGiOhMoves.XyzSummon"/>): the materials stay shown where they were while the monster rises
/// above its zone, then they rise to it and go under it, and it lands with them on its zone.</item>
/// <item>A negated activation or effect (<see cref="ActivationNegatedEvent"/>, <see cref="SkillNegatedEvent"/>): the card greys out
/// a moment where it is, with the negation sound.</item>
/// </list>
/// </summary>
public sealed class YuGiOhActivations : IDisposable
{
    readonly YuGiOhGameSession session;
    readonly ArcDriver driver;
    readonly YuGiOhPresentation look;
    readonly Presenter presenter;
    readonly List<IDisposable> subscriptions = [];

    // Spells whose activation their flight from the hand already showed
    readonly HashSet<CardBase> shownOnTheWay = new(ReferenceEqualityComparer.Instance);
    // Xyz materials that left their zones and haven't gone under their monster yet: as the game moved them, and as shown
    readonly List<CardBase> gathering = [];
    // Each Xyz Summon's materials, in the order the summons were made (their flights play in that order)
    readonly Queue<IReadOnlyList<CardBase>> summonMaterials = new();
    readonly Dictionary<CardBase, Card> shownMaterials = new(ReferenceEqualityComparer.Instance);

    public YuGiOhActivations(YuGiOhGameSession session, ArcDriver driver, YuGiOhPresentation look)
    {
        this.session = session;
        this.driver = driver;
        this.look = look;
        presenter = driver.ContextFor(BoardSide.Both).Presenter;
        presenter.UsePath(YuGiOhMoves.PlayFromHand, PlayFromHand);
        presenter.UsePath(YuGiOhMoves.XyzSummon, XyzSummon);

        var events = session.EventBus;
        subscriptions.Add(events.Subscribe<SkillUseStartedEvent>(started =>
        {
            OnActivated(started.Run);
            return Task.CompletedTask;
        }));
        // Activated from the hand: once its costs are paid the card is wherever they sent it; if it's still in the hand, it goes back
        subscriptions.Add(events.Subscribe<ChainLinkAddedEvent>(added =>
        {
            LetGo(added.Link.Run);
            return Task.CompletedTask;
        }));
        subscriptions.Add(events.Subscribe<SkillUseEndedEvent>(ended =>
        {
            LetGo(ended.Run);
            return Task.CompletedTask;
        }));
        subscriptions.Add(events.Subscribe<ActivationNegatedEvent>(negated =>
        {
            OnNegated(negated.Link.Run);
            return Task.CompletedTask;
        }));
        subscriptions.Add(events.Subscribe<SkillNegatedEvent>(negated =>
        {
            OnNegated(negated.Run);
            return Task.CompletedTask;
        }));
        // Nothing shown above the board outlives a settled game: whatever wasn't gathered or let go is taken away (and named)
        events.Settled += OnSettled;
        subscriptions.Add(new Disposable(() => events.Settled -= OnSettled));
        subscriptions.Add(events.Subscribe<CardsMovedEvent>(moved =>
        {
            OnMoved(moved);
            return Task.CompletedTask;
        }));
    }

    private CardFlightLayer? Flights => presenter.Flights;

    #region Activations
    private void OnActivated(SkillRun run)
    {
        var (card, from) = (run.Activation.Card, run.Activation.From);
        if(!driver.Shows(from)) return;
        var area = session.PlayAreaOf(run.Player);
        var context = driver.ContextFor(driver.SideOf(area));
        var view = driver.ViewOf(from);
        if(from is Hand) context.Present(() => RevealFromHand(card, view, area, context));
        else context.Present(() => ActivateInPlace(card, view, context));
    }

    // Rises with the activation sound, goes back down where it is
    private async Task ActivateInPlace(CardBase card, IZoneView view, PresentationContext context)
    {
        if(shownOnTheWay.Remove(card)) return;
        if(Flights is not { } flights || !Presenter.Animates(context.Side)) return;

        var node = view.FindCardNode(card);
        var rest = node?.GetGlobalTransform() ?? view.GetCardTransform(card);
        var copy = flights.CreateCopy(card, rest, true, view.Sleeve);
        SetHidden(node, true);

        context.PlaySfx(YuGiOhSfx.Activation);
        await flights.PlayPoses(copy, () => rest, look.Rise);

        copy.QueueFree();
        SetHidden(node, false);
    }

    // Out of the hand to the middle of the field, turning face up; rises and stays up until the card moves on
    private async Task RevealFromHand(CardBase card, IZoneView hand, PlayAreaBase area, PresentationContext context)
    {
        if(Flights is not { } flights || !Presenter.Animates(context.Side)) return;

        var node = hand.FindCardNode(card);
        var from = node?.GetGlobalTransform() ?? hand.GetCardTransform(card);
        var startsFaceUp = node?.IsFront ?? false;
        var shownAt = RevealSpot(area);
        var copy = flights.CreateCopy(card, from, startsFaceUp, hand.Sleeve);
        SetHidden(node, true);

        await flights.Travel(copy, from, () => shownAt, look.RevealFromHand, Revealing(copy, !startsFaceUp));
        context.PlaySfx(YuGiOhSfx.Activation);
        await flights.PlayPoses(copy, () => shownAt, look.RiseFromHand);

        presenter.Sightings.Park(card, CardFlightLayer.Posed(shownAt, look.RiseFromHand.End), () =>
        {
            copy.QueueFree();
            SetHidden(node, false);
        });
    }

    // The card held up from the hand goes back to it, unless it already went somewhere (its arrival took it down)
    private void LetGo(SkillRun run)
    {
        var card = run.Activation.Card;
        driver.ContextFor(BoardSide.Both).Present(() => presenter.Sightings.Unpark(card));
    }

    // A spell from the hand: over its zone face up, rises there, goes down onto it
    private async Task PlayFromHand(CardFlight flight)
    {
        var flips = !flight.StartsFaceUp;
        if(flips) flight.Copy.IsFront = false;
        await flight.Layer.Travel(flight.Copy, flight.From, flight.To, flight.Timing, Revealing(flight.Copy, flips));
        shownOnTheWay.Add(flight.Card);
        flight.Context.PlaySfx(YuGiOhSfx.Activation);
        await flight.Layer.PlayPoses(flight.Copy, flight.To, look.Rise);
    }

    // Turning over on the way when `flips` (narrowing to its edge, then showing its face)
    private static Func<float, CardPose>? Revealing(Card copy, bool flips) => !flips ? null : weight =>
    {
        if(weight >= 0.5f && GodotObject.IsInstanceValid(copy)) copy.IsFront = true;
        return CardPose.Rest with { Width = Mathf.Abs(Mathf.Cos(Mathf.Pi * weight)) };
    };

    // Greys the card out where it's shown now (wherever its activation sent it), then back
    private void OnNegated(SkillRun run)
    {
        var card = run.Activation.Card;
        var context = driver.ContextFor(driver.SideOf(session.PlayAreaOf(run.Player)));
        context.Present(async () =>
        {
            context.PlaySfx(YuGiOhSfx.Negated);
            if(Flights is not { } flights || !Presenter.Animates(context.Side)) return;
            var node = driver.Views.Select(view => view.FindCardNode(card)).FirstOrDefault(found => found is not null);
            if(node is null) return;

            await flights.Animate(look.NegatedGreyOut, weight => Tint(node, Colors.White.Lerp(look.NegatedColor, weight)));
            await flights.Wait(look.NegatedHold);
            await flights.Animate(look.NegatedFade, weight => Tint(node, look.NegatedColor.Lerp(Colors.White, weight)));
        });
    }

    private static void Tint(Card node, Color color)
    {
        // Its whole face, keeping whether it's shown (a node hidden for an animation stays hidden)
        if(GodotObject.IsInstanceValid(node)) node.Modulate = color with { A = node.Modulate.A };
    }

    // The middle of the player's field, upright, RevealScale big
    private Transform2D RevealSpot(PlayAreaBase area)
    {
        var center = driver.AreaViews.TryGetValue(area, out var view)
            ? CenterOf(view)
            : CenterOf(Flights!);
        var scale = look.RevealScale;
        return new Transform2D(0, new Vector2(scale, scale), 0, center - SizeConstants.CardDefaultSize * scale / 2);
    }
    #endregion

    #region Xyz Summons
    private void OnMoved(CardsMovedEvent moved)
    {
        // A material leaving its zone for the summon's transit: still shown there until the monster gathers it
        if(moved.To is Transit && driver.Shows(moved.From))
        {
            var view = driver.ViewOf(moved.From);
            var context = driver.ContextFor(driver.SideOf(moved.PlayArea));
            foreach(var material in moved.Cards)
            {
                gathering.Add(material);
                context.Present(() => KeepShowing(material, view, context));
            }
        }
        // The monster itself arriving (every move of the summon has its reason, the materials' too)
        if(moved.Reason is ArC.CardGames.Actions.PlayUnitRequest { Mechanic: XyzSummonMechanic } summon && moved.Cards.Any(card => card.IsSame(summon.Card)))
        {
            summonMaterials.Enqueue(gathering.ToList());
            gathering.Clear();
        }
    }

    private void KeepShowing(CardBase material, IZoneView zone, PresentationContext context)
    {
        if(Flights is not { } flights || !Presenter.Animates(context.Side)) return;
        var node = zone.FindCardNode(material);
        var at = node?.GetGlobalTransform() ?? presenter.Sightings.LastTransform(material) ?? zone.GetCardTransform(material);
        shownMaterials[material] = flights.CreateCopy(material, at, node?.IsFront ?? true, zone.Sleeve);
    }

    // Up above its zone; the materials rise to it and go under it (one may already be on its zone, so they meet it up
    // there, where each one's move shows), then it lands with them
    private async Task XyzSummon(CardFlight flight)
    {
        var waiting = new CardPose(Lift: new(0, -look.XyzHoverHeight), Scale: look.XyzHoverScale);
        Transform2D Above() => CardFlightLayer.Posed(flight.To(), waiting);

        await flight.Layer.Travel(flight.Copy, flight.From, Above, flight.Timing);
        var materials = summonMaterials.TryDequeue(out var cards) ? cards : [];
        // Under the monster: drawn after it would be on top
        foreach(var material in materials)
        {
            if(shownMaterials.TryGetValue(material, out var shown)) shown.GetParent().MoveChild(shown, flight.Copy.GetIndex());
        }
        var gathered = materials.Where(shownMaterials.ContainsKey).Select(material => shownMaterials[material]).ToList();
        foreach(var material in materials) shownMaterials.Remove(material);
        await Task.WhenAll(gathered.Select(copy => flight.Layer.Travel(copy, copy.GetGlobalTransform(), Above, look.XyzGather)));

        // Down together: the materials follow the monster to its zone, then go
        await Task.WhenAll(gathered.Select(copy => flight.Layer.Travel(copy, Above(), flight.To, look.XyzLand))
            .Append(flight.Layer.Travel(flight.Copy, Above(), flight.To, look.XyzLand)));
        foreach(var copy in gathered) copy.QueueFree();
    }
    #endregion

    private Task OnSettled()
    {
        driver.ContextFor(BoardSide.Both).Present(() =>
        {
            foreach(var (material, copy) in shownMaterials)
            {
                GD.PushWarning($"{nameof(YuGiOhActivations)}: {material.Name} was still shown as an Xyz material once the game settled");
                if(GodotObject.IsInstanceValid(copy)) copy.QueueFree();
            }
            shownMaterials.Clear();
            summonMaterials.Clear();
            foreach(var card in presenter.Sightings.UnparkAll())
            {
                GD.PushWarning($"{nameof(YuGiOhActivations)}: {card.Name} was still held up after its activation once the game settled");
            }
        });
        return Task.CompletedTask;
    }

    // The control's centre on screen, rotated or not (the far side's play area is turned half a turn)
    public static Vector2 CenterOf(Control control) => control.GetGlobalTransform() * (control.Size / 2);

    private static void SetHidden(Card? node, bool hidden)
    {
        if(node is not null && GodotObject.IsInstanceValid(node)) node.Modulate = hidden ? Colors.Transparent : Colors.White;
    }

    public void Dispose()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
        foreach(var copy in shownMaterials.Values.Where(GodotObject.IsInstanceValid)) copy.QueueFree();
        shownMaterials.Clear();
    }
}
