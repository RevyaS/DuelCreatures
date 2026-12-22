using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// A CardLineDynamic bound to an ArC zone: as many cards as the zone holds, overlapping when they don't fit, e.g. a hand
/// (<see cref="HandZone"/>) or a life pile. With HideCards (an opponent's hand) every card shows its back; otherwise each
/// shows its own facing. Cards always stand: a zone whose cards rest needs a CardLineStaticBound.
/// </summary>
[Tool]
public partial class CardLineDynamicBound : CardLineDynamic, IZoneView, IBindable<GroupSpace>, IShowsPartOfZone
{
    // The facing of each card shown, as of the last change presented; HideCards hides them all regardless
    readonly Dictionary<CardBase, Facing> facings = new(ReferenceEqualityComparer.Instance);

    public ICardSpace? Space { get; private set; }

    public event Action<ZoneSnapshot>? Presented;
    public event Action<IZoneView, CardBase?>? Clicked;
    public event Action<IZoneView, CardBase?>? LongPressed;

    [Export] public Color HighlightColor { get; set; } = new(1f, 0.85f, 0.2f);
    [Export] public float HighlightWidth { get; set; } = 4;
    [Export] public Color CardHighlightColor { get; set; } = new(1f, 0.85f, 0.2f);
    /// <summary>The block over the line while it's targeted (e.g. a YuGiOh direct attack on its player).</summary>
    [Export] public Color TargetColor { get; set; } = new(1f, 0.85f, 0.2f, 0.35f);

    ColorRect? targetBlock;

    public void SetTargeted(bool targeted) => ZoneInput.ShowTargetBlock(this, ref targetBlock, TargetColor, targeted);

    CardLineInput? input;
    CardLineInput LineInput => input ?? throw new InvalidOperationException($"{Name} takes no input before it's ready");

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        input = new(this, HighlightColor, HighlightWidth, CardHighlightColor);
        input.Clicked += card => Clicked?.Invoke(this, card);
        input.LongPressed += card => LongPressed?.Invoke(this, card);
        input.Dropped += (card, choice, onto) => CardDropped?.Invoke(this, card, choice, onto);
    }

    public event Action<IZoneView, CardBase, DropChoice, CardBase?>? CardDropped;
    public event Action<IZoneView, GestureDetector.SwipeDirection>? Swiped;
    public event Action<IZoneView, AimStep, Vector2>? Aiming;

    public void SetDraggable(Func<CardBase, bool>? cards) => LineInput.SetDraggable(cards);
    public void OfferDrop(DropOffer? offer) => LineInput.OfferDrop(offer);
    public void SetGestures(bool swipes, bool aims) => LineInput.SetGestures(swipes, aims);
    public void SetHighlight(bool zone, Func<CardBase, bool>? cards) => LineInput.SetHighlight(zone, cards);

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
        facings.Clear();
        foreach(var card in ZoneSnapshot.Of(space).Cards)
        {
            Add(card);
        }
    }

    public ZoneSnapshot Displayed => new(GetNonEmptyCards()
        .Select(node => new CardSnapshot(node.CurrentCard, node.IsFront ? Facing.UP : Facing.DOWN))
        .ToList(), null);

    public ZoneSnapshot VisiblePart(ZoneSnapshot zone) => HideCards
        ? zone with { Cards = zone.Cards.Select(card => card with { Facing = Facing.DOWN }).ToList() }
        : zone;

    public int? ShownTotal => null;

    public void Apply(ZoneChange change, PresentationContext? presentation)
    {
        switch(change)
        {
            case ZoneCardsArrived arrived:
                foreach(var arriving in arrived.Cards)
                {
                    var card = ZonePresentation.Find(change.After, arriving);
                    presentation.PresentArrival(card.Card,
                        source => MoveFrom(source, arrived.Move),
                        this, arrived.From, () => Add(card), !HideCards && card.IsFaceUp);
                }
                break;

            case ZoneCardsLeft left:
                presentation.Present(() =>
                {
                    foreach(var leaving in left.Cards)
                    {
                        presentation.Leaving(leaving, this);
                        RemoveCard(leaving);
                        facings.Remove(leaving);
                    }
                });
                break;

            case ZoneCardTurned turned:
                var after = ZonePresentation.Find(change.After, turned.Card);
                presentation.Present(async () =>
                {
                    facings[turned.Card] = after.Facing;
                    if(HideCards) return;
                    var node = FindCardNode(turned.Card) ?? throw new InvalidOperationException($"{GetPath()} doesn't show {turned.Card.Name}, which was turned");
                    await ZonePresentation.Flip(presentation, node, after.IsFaceUp);
                });
                break;

            default:
                throw new NotSupportedException($"{Name} can't show a {change.GetType().Name}");
        }
        presentation.Present(() => Presented?.Invoke(change.After));
    }

    /// <summary>How a card arriving from <paramref name="source"/> moves here: as the game's presentation says (<paramref name="move"/>) unless the zone says.</summary>
    protected virtual CardMove MoveFrom(ICardLocation? source, CardMove move) => move;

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
    }

    // Runs whenever the line renders: keeps each card's facing (the base shows every card face up unless HideCards)
    protected override void ConfigureCard(Card card)
    {
        card.IsFront = !HideCards && (card.CurrentCard is null || !facings.TryGetValue(card.CurrentCard, out var facing) || facing == Facing.UP);
    }

    private void Add(CardSnapshot card)
    {
        facings[card.Card] = card.Facing;
        AddCard(ZonePresentation.CreateNode(card));
    }
}
