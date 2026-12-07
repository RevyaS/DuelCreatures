using System;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// Several cards side by side in a fixed number of slots (MaxCards), e.g. a damage zone, a banish row, a back stage.
/// Cards keep their own facing and orientation, so one can be flipped face-down or rested (laid sideways) in place,
/// or arrive rested. A card arriving on a full line takes an extra slot until one leaves (a bloom: the new member
/// arrives before the old one goes under it). With HideCards (e.g. a stock) every card shows its back; with ShowCount
/// the %CardCount label says how many it holds.
/// </summary>
[Tool]
public partial class LineZone : CardLineStatic, IZoneView, IBindable<GroupSpace>, ICardsUnderPointer, IShowsPartOfZone
{
    public ICardSpace? Space { get; private set; }

    /// <summary>Pressing a card asks to show the whole zone (<see cref="InspectRequested"/>).</summary>
    [Export] public bool Inspectable { get; set; }

    private bool _hideCards;
    /// <summary>Every card shows its back, whatever its facing in the game (e.g. a stock).</summary>
    [Export]
    public bool HideCards
    {
        get => _hideCards;
        set
        {
            _hideCards = value;
            Render();
        }
    }

    private bool _showCount;
    /// <summary>The %CardCount label shows how many cards it holds.</summary>
    [Export]
    public bool ShowCount
    {
        get => _showCount;
        set
        {
            _showCount = value;
            Render();
        }
    }

    Label? count;

    public event Action<ZoneSnapshot>? Presented;
    public event Action<IZoneView>? InspectRequested;
    public event Action<IZoneView, CardBase?>? Clicked;
    public event Action<IZoneView, CardBase?>? LongPressed;

    [Export] public Color HighlightColor { get; set; } = new(1f, 0.85f, 0.2f);
    [Export] public float HighlightWidth { get; set; } = 4;
    [Export] public Color CardHighlightColor { get; set; } = new(1f, 0.85f, 0.2f);

    ReferenceRect? highlight;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        highlight = ZoneInput.AddHighlight(this, HighlightColor, HighlightWidth);
        // Inspectable: a press also asks to show the whole zone
        CardPressed += node =>
        {
            if(node.CurrentCard is { } card) Clicked?.Invoke(this, card);
            if(Inspectable && Space is not null) InspectRequested?.Invoke(this);
        };
        CardLongPressed += node =>
        {
            if(node.CurrentCard is { } card) LongPressed?.Invoke(this, card);
        };
    }

    public event Action<IZoneView, CardBase, DropChoice, CardBase?>? CardDropped;
    public event Action<IZoneView, GestureDetector.SwipeDirection>? Swiped;
    public event Action<IZoneView, AimStep, Vector2>? Aiming;

    DropChoicesOverlay? drops;

    public void SetDraggable(Func<CardBase, bool>? cards)
    {
        CanDragCard = cards is null ? null : node => node.CurrentCard is { } card && cards(card);
        Draggable = cards is not null;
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
        if(swipes || aims) throw new NotSupportedException($"{GetPath()} ({GetType().Name}) doesn't take swipes or aims; only CardSlot and CardBox do");
    }

    public void SetHighlight(bool zone, Func<CardBase, bool>? cards)
    {
        if(highlight is not null) highlight.Visible = zone;
        OutlineCard = cards is null ? null : node => node.CurrentCard is { } card && cards(card) ? CardHighlightColor : null;
        Refresh();
    }

    public CardBase? CardAt(Vector2 globalPoint)
        => GetNonEmptyCards().FirstOrDefault(node => UnderPointer.Contains(node, globalPoint))?.CurrentCard;

    public Rect2? CardRect(CardBase card)
        => FindCardNode(card)?.GetParent() is Control slot ? slot.GetGlobalRect() : null;

    public void UseSleeve(DuelCreatures.Data.SleeveInfo sleeve) => SleeveInfo = sleeve;

    public DuelCreatures.Data.SleeveInfo? Sleeve => SleeveInfo;

    public void Resync()
    {
        if(Space is GroupSpace space) Bind(space);
    }

    public void Bind(GroupSpace space)
    {
        Space = space;
        ClearCards();
        foreach(var card in ZoneSnapshot.Of(space).Cards)
        {
            Add(card);
        }
    }

    public ZoneSnapshot VisiblePart(ZoneSnapshot zone) => HideCards
        ? zone with { Cards = zone.Cards.Select(card => card with { Facing = Facing.DOWN }).ToList() }
        : zone;

    public int? ShownTotal => null;

    public ZoneSnapshot Displayed => new(GetNonEmptyCards()
        .Select(node => new CardSnapshot(node.CurrentCard, node.IsFront ? Facing.UP : Facing.DOWN, OrientationOf(node)))
        .ToList(), null);

    public void Apply(ZoneChange change, PresentationContext? presentation)
    {
        switch(change)
        {
            case ZoneCardsArrived arrived:
                foreach(var arriving in arrived.Cards)
                {
                    var card = ZonePresentation.Find(change.After, arriving);
                    // At its place in the zone (a bloomed member takes the place of the one it bloomed from), not always last
                    var index = IndexIn(change.After, arriving);
                    presentation.PresentArrival(card.Card, arrived.Move, this, arrived.From, () => Add(card, index), !HideCards && card.IsFaceUp);
                }
                break;

            case ZoneCardsLeft left:
                presentation.Present(() =>
                {
                    foreach(var leaving in left.Cards)
                    {
                        presentation.Leaving(leaving, this);
                        RemoveCard(leaving);
                    }
                    Refresh();
                });
                break;

            case ZoneCardTurned turned:
                var after = ZonePresentation.Find(change.After, turned.Card);
                presentation.Present(async () =>
                {
                    var node = FindCardNode(turned.Card) ?? throw new InvalidOperationException($"{GetPath()} doesn't show {turned.Card.Name}, which was turned");
                    if(!HideCards) await ZonePresentation.Flip(presentation, node, after.IsFaceUp);
                    Turn(node, after.Orientation);
                });
                break;

            default:
                throw new NotSupportedException($"{Name} can't show a {change.GetType().Name}");
        }
        presentation.Present(() => Presented?.Invoke(change.After));
    }

    // The height it keeps when empty: a card at CardScale, plus this (the margins around the card row)
    private float _emptyHeightPadding = 4;
    [Export]
    public float EmptyHeightPadding
    {
        get => _emptyHeightPadding;
        set
        {
            _emptyHeightPadding = value;
            Render();
        }
    }

    protected override void RenderCore()
    {
        base.RenderCore();
        ZoneLayout.KeepCardHeight(this, CardScale, EmptyHeightPadding);
        count ??= GetNodeOrNull<Label>("%CardCount");
        if(count is not null)
        {
            count.Visible = ShowCount;
            count.Text = GetNonEmptyCards().Count().ToString();
        }
    }

    // Runs whenever the line renders: HideCards turns every card's back up (each card keeps its facing otherwise)
    protected override void ConfigureCard(Card card)
    {
        if(HideCards) card.IsFront = false;
    }

    private static int IndexIn(ZoneSnapshot snapshot, CardBase card)
    {
        for(int i = 0; i < snapshot.Cards.Count; i++)
        {
            if(ReferenceEquals(snapshot.Cards[i].Card, card)) return i;
        }
        return snapshot.Cards.Count;
    }

    private void Add(CardSnapshot card, int? index = null)
    {
        var node = ZonePresentation.CreateNode(card);
        if(index is { } at) AddCard(node, at);
        else AddCard(node);
        // AddCard shows new cards face up; this zone shows the card's own facing
        node.IsFront = !HideCards && card.IsFaceUp;
        Turn(node, card.Orientation);
        Refresh();
    }
}
