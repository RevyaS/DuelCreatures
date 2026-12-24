using System;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// A pile showing its top card and, with ShowCount, how many it holds (a deck, a graveyard, a drop zone, the soul).
/// The top card shows its back when the game hides the zone (a deck). It only changes through its ArC zone. Cards a presenter holds elsewhere (e.g. guards still shown in
/// the guard zone) aren't shown here until they are let go.
/// </summary>
[Tool]
public partial class StackZone : CardVerticalStack, IZoneView, IBindable<GroupSpace>, IShowsPartOfZone
{
    Presenter? presenter;
    ZoneSnapshot shownSnapshot = ZoneSnapshot.Empty;

    public ICardSpace? Space { get; private set; }

    /// <summary>To debug: its cards show their fronts, also those the game hides (a deck, the opponent's hand) or turned face down.</summary>
    [Export] public bool AlwaysShowCards { get; set { field = value; Resync(); } }

    bool hidden;
    public bool HideCards => hidden && !AlwaysShowCards;

    public void SetHidden(bool hidden)
    {
        this.hidden = hidden;
        Resync();
    }

    /// <summary>Pressing it lists the whole zone (ArcDriver.ZoneInspected).</summary>
    [Export] public bool Inspectable { get; set; }

    public event Action<ZoneSnapshot>? Presented;
    public event Action<IZoneView, CardBase?>? Clicked;
    // A pile isn't long pressed: it lists its cards when pressed (Inspectable)
    public event Action<IZoneView, CardBase?>? LongPressed { add {} remove {} }

    [Export] public Color HighlightColor { get; set { field = value; RenderHighlights(); } } = new(1f, 0.85f, 0.2f);
    [Export] public float HighlightWidth { get; set { field = value; RenderHighlights(); } } = 4;
    [Export] public Color CardHighlightColor { get; set { field = value; RenderHighlights(); } } = new(1f, 0.85f, 0.2f);
    /// <summary>Editor only: shows the colours above, the zone highlighted, with the outline of a highlighted card.</summary>
    [Export] public bool PreviewHighlights { get; set { field = value; RenderHighlights(); } }

    ReferenceRect? highlight;
    Func<CardBase, bool>? highlightedCards;

    private void RenderHighlights()
    {
        if(EditorSample.Shows(this)) ZoneLookPreview.Render(this, PreviewHighlights, HighlightColor, HighlightWidth, CardHighlightColor, CardScale);
    }

    public override void _Ready()
    {
        base._Ready();
        RenderHighlights();
        if(Engine.IsEditorHint()) return;
        highlight = ZoneInput.AddHighlight(this, HighlightColor, HighlightWidth);
        // Its PressArea takes the presses, whatever its scene draws over it
        BoardMouse.LetThroughIn(this);
    }

    public event Action<IZoneView, CardBase, DropChoice, CardBase?>? CardDropped;
    // Only a zone of one card swipes or is aimed from (SetGestures)
    public event Action<IZoneView, GestureDetector.SwipeDirection>? Swiped { add {} remove {} }
    public event Action<IZoneView, AimStep, Vector2>? Aiming { add {} remove {} }

    DropChoicesOverlay? drops;

    public void SetDraggable(Func<CardBase, bool>? cards)
    {
        if(cards is not null) throw new NotSupportedException($"{GetPath()} ({GetType().Name}) can't have cards dragged out of it yet");
    }

    public void OfferDrop(DropOffer? offer)
    {
        if(offer is null && drops is null) return;
        if(drops is null)
        {
            drops = DropChoicesOverlay.For(this);
            drops.Dropped += (card, choice, onto) => CardDropped?.Invoke(this, card, choice, onto);
        }
        drops.Offer(offer);
    }

    // Only a zone of one card swipes or is aimed from
    public void SetGestures(bool swipes, bool aims)
    {
        if(swipes || aims) throw new NotSupportedException($"{GetPath()} ({GetType().Name}) doesn't take swipes or aims; only a CardSlot does");
    }

    public void SetHighlight(bool zone, Func<CardBase, bool>? cards)
    {
        if(highlight is not null) highlight.Visible = zone;
        highlightedCards = cards;
        OutlineTop();
    }

    private void OutlineTop()
    {
        if(VisiblePart(shownSnapshot).Top is { } top && FindCardNode(top.Card) is { } node)
        {
            node.Outline = highlightedCards?.Invoke(top.Card) == true ? CardHighlightColor : null;
        }
    }

    public void Bind(GroupSpace space)
    {
        Space = space;
        Render(ZoneSnapshot.Of(space));
    }

    public void UseSleeve(DuelCreatures.Data.SleeveInfo sleeve) => SleeveInfo = sleeve;

    public DuelCreatures.Data.SleeveInfo? Sleeve => SleeveInfo;

    public void Resync()
    {
        if(Space is GroupSpace space) Bind(space);
    }

    public ZoneSnapshot Displayed
    {
        get
        {
            var top = VisiblePart(shownSnapshot).Top;
            if(top is null || FindCardNode(top.Value.Card) is not { } node) return ZoneSnapshot.Empty;
            return new([ new(node.CurrentCard, node.IsFront ? Facing.UP : Facing.DOWN) ], null);
        }
    }

    // Only the top card that isn't held elsewhere, as it is shown
    public ZoneSnapshot VisiblePart(ZoneSnapshot zone)
    {
        var top = zone.Cards.LastOrDefault(card => !IsHeld(card.Card));
        if(top.Card is null) return ZoneSnapshot.Empty;
        return new([ AsShown(top) ], null);
    }

    // How a card shows here: hidden ones show their backs, AlwaysShowCards every front
    private CardSnapshot AsShown(CardSnapshot card)
        => AlwaysShowCards ? card with { Facing = Facing.UP } : HideCards ? card with { Facing = Facing.DOWN } : card;

    public int? ShownTotal => ShowCount ? CountValue : null;

    public void Apply(ZoneChange change, PresentationContext? presentation)
    {
        presenter = presentation?.Presenter ?? presenter;
        switch(change)
        {
            case ZoneCardsArrived arrived:
                var arriving = arrived.Cards.Where(card => !IsHeld(card)).ToList();
                if(arriving.Count == 0)
                {
                    presentation.Present(() => Render(change.After));
                }
                foreach(var card in arriving)
                {
                    var snapshot = AsShown(ZonePresentation.Find(change.After, card));
                    presentation.PresentArrival(card, arrived.Move, this, arrived.From, () => Render(change.After), snapshot.IsFaceUp);
                }
                break;

            case ZoneCardsLeft left:
                presentation.Present(() =>
                {
                    foreach(var leaving in left.Cards) presentation.Leaving(leaving, this);
                    Render(change.After);
                });
                break;

            case ZoneCardTurned turned:
                var after = AsShown(ZonePresentation.Find(change.After, turned.Card));
                presentation.Present(async () =>
                {
                    if(FindCardNode(turned.Card) is { } node)
                    {
                        await ZonePresentation.Flip(presentation, node, after.IsFaceUp);
                    }
                    Render(change.After);
                });
                break;

            case ZoneShuffled:
                presentation.Present(async () =>
                {
                    var flights = presentation?.Presenter.Flights;
                    if(presentation is not null && flights is not null && Presenter.Animates(presentation.Side) && change.After.Count > 0)
                    {
                        await flights.Shuffle(GetCardTransform(null), SleeveInfo);
                    }
                    Render(change.After);
                });
                break;

            default:
                throw new NotSupportedException($"{Name} can't show a {change.GetType().Name}");
        }
        presentation.Present(() => Presented?.Invoke(change.After));
    }

    // A press is a click on its top card (the pile itself when empty)
    protected override void OnPressed() => Clicked?.Invoke(this, VisiblePart(shownSnapshot).Top?.Card);

    private bool IsHeld(CardBase card) => presenter?.IsHeld(card) ?? false;

    private void Render(ZoneSnapshot snapshot)
    {
        shownSnapshot = snapshot;
        var visible = VisiblePart(snapshot);
        CountValue = snapshot.Count;

        if(visible.Top is not { } top)
        {
            ClearCard();
            return;
        }
        if(FindCardNode(top.Card) is null)
        {
            SetCard(top.Card);
        }
        FindCardNode(top.Card)!.IsFront = top.IsFaceUp;
        OutlineTop();
    }
}
