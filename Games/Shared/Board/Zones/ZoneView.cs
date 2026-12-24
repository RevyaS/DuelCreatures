using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// The cards of an ArC zone holding several (a hand, a damage zone, a back stage). They only change through the zone:
/// ArcDriver binds it and passes on its changes, and nothing else can add or remove a card. A prompt shows cards that
/// aren't there yet with <see cref="Preview"/>. Each card keeps its own facing and orientation.
/// </summary>
[Tool]
public partial class ZoneView : CardHolder, IDragsCards, IBindable<GroupSpace>, ICardsUnderPointer, IShowsPartOfZone
{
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

    /// <summary>Pressing a card lists the whole zone (ArcDriver.ZoneInspected).</summary>
    [Export] public bool Inspectable { get; set; }

    /// <summary>The colours of what can be clicked (ZoneLook.tres).</summary>
    [Export] public ZoneLook? Look { get; set { field = value; RenderHighlights(); } }
    /// <summary>The block over the zone while it's targeted (e.g. a YuGiOh direct attack on its player's hand).</summary>
    [Export] public Color TargetColor { get; set { field = value; RenderHighlights(); } } = new(1f, 0.85f, 0.2f, 0.35f);
    /// <summary>Editor only: shows the colours above, the zone highlighted and targeted, with the outline of a highlighted card.</summary>
    [Export] public bool PreviewHighlights { get; set { field = value; RenderHighlights(); } }

    public event Action<ZoneSnapshot>? Presented;
    public event Action<IZoneView, CardBase?>? Clicked;
    public event Action<IZoneView, CardBase?>? LongPressed;
    public event Action<IZoneView, CardBase, DropChoice, CardBase?>? CardDropped;

    ZoneMarks? marks;

    private void RenderHighlights()
    {
        if(EditorSample.Shows(this)) ZoneLookPreview.Render(this, PreviewHighlights, Look, Cards.CardScale, TargetColor);
    }

    public override void _Ready()
    {
        RenderHighlights();
        if(Engine.IsEditorHint()) return;
        marks = new ZoneMarks(this, Look);
        marks.CardDropped += (card, choice, onto) => CardDropped?.Invoke(this, card, choice, onto);
        Cards.CardPressed += node =>
        {
            if(node.CurrentCard is { } card) Clicked?.Invoke(this, card);
        };
        Cards.CardLongPressed += node =>
        {
            if(node.CurrentCard is { } card) LongPressed?.Invoke(this, card);
        };

        // Cards keep their own presses, so what reaches the zone is a tap on its empty space
        ZoneInput.PassClicksToZone(this);
        var taps = new GestureDetector { Name = "EmptySpaceTaps" };
        AddChild(taps);
        taps.Tapped += () => Clicked?.Invoke(this, null);
    }

    #region Content
    public void Bind(GroupSpace space)
    {
        Space = space;
        Render(ZoneSnapshot.Of(space).Cards.Select(AsShown));
    }

    public void Resync()
    {
        if(Space is GroupSpace space) Bind(space);
    }

    /// <summary>
    /// Shows <paramref name="placed"/> face up after the zone's own cards, to preview an answer; the zone itself doesn't
    /// change. Each call replaces the last preview, until <see cref="Resync"/>.
    /// </summary>
    public void Preview(IEnumerable<CardBase> placed)
    {
        Resync();
        foreach(var card in placed) Place(new(card, Facing.UP));
    }

    public ZoneSnapshot Displayed => new(Cards.GetNonEmptyCards()
        .Select(node => new CardSnapshot(node.CurrentCard, node.IsFront ? Facing.UP : Facing.DOWN, Cards.OrientationOf(node)))
        .ToList(), null);

    public ZoneSnapshot VisiblePart(ZoneSnapshot zone) => zone with { Cards = zone.Cards.Select(AsShown).ToList() };

    private CardSnapshot AsShown(CardSnapshot card) => ZonePresentation.AsShown(card, HideCards, AlwaysShowCards);

    public int? ShownTotal => null;

    public void Apply(ZoneChange change, PresentationContext? presentation)
    {
        switch(change)
        {
            case ZoneCardsArrived arrived:
                foreach(var arriving in arrived.Cards)
                {
                    var card = AsShown(ZonePresentation.Find(change.After, arriving));
                    // At its place in the zone (a bloomed member takes the place of the one it bloomed from), not always last
                    var index = change.After.Cards.TakeWhile(other => !other.Card.IsSame(arriving)).Count();
                    presentation.PresentArrival(arriving, arrived.Move, this, arrived.From, () => Place(card, index), card.IsFaceUp);
                }
                break;

            case ZoneCardsLeft left:
                presentation.Present(() =>
                {
                    foreach(var leaving in left.Cards)
                    {
                        presentation.Leaving(leaving, this);
                        Cards.RemoveCard(leaving);
                    }
                });
                break;

            case ZoneCardTurned turned:
                var after = AsShown(ZonePresentation.Find(change.After, turned.Card));
                presentation.Present(async () =>
                {
                    var node = FindCardNode(turned.Card) ?? throw new InvalidOperationException($"{GetPath()} doesn't show {turned.Card.Name}, which was turned");
                    await ZonePresentation.Flip(presentation, node, after.IsFaceUp);
                    Cards.Turn(node, after.Orientation);
                });
                break;

            default:
                throw new NotSupportedException($"{Name} can't show a {change.GetType().Name}");
        }
        presentation.Present(() => Presented?.Invoke(change.After));
    }
    #endregion

    #region Look
    public SleeveInfo? Sleeve => Cards.SleeveInfo;

    public void UseSleeve(SleeveInfo sleeve) => Cards.SleeveInfo = sleeve;

    public void SetHighlight(bool zone, Func<CardBase, bool>? cards)
    {
        marks?.Highlight(zone, cards);
        Cards.OutlineCard = cards is null ? null : node => node.CurrentCard is { } card ? marks?.OutlineOf(card) : null;
    }

    public void SetTargeted(bool targeted) => marks?.ShowTargeted(targeted, TargetColor);
    #endregion

    #region Input
    public CardBase? CardAt(Vector2 globalPoint)
        => UnderPointer.Find(Cards.GetNonEmptyCards(), globalPoint)?.CurrentCard;

    public Rect2? CardRect(CardBase card)
        => FindCardNode(card)?.GetParent() is Control slot ? slot.GetGlobalRect() : null;

    public void SetDraggable(Func<CardBase, bool>? cards)
    {
        Cards.CanDragCard = cards is null ? null : node => node.CurrentCard is { } card && cards(card);
        Cards.Draggable = cards is not null;
    }

    public void OfferDrop(DropOffer? offer) => marks?.OfferDrop(offer);
    #endregion
}
