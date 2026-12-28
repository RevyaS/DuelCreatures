using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

/// <summary>
/// A row of cards, layout only: whoever holds it (a <see cref="CardHolder"/>) says which cards. With <see cref="MaxCards"/>
/// it always takes the room of that many cards, and <see cref="Alignment"/> places the cards within it; without, it takes
/// any number, overlapping them when they don't fit its width.
/// </summary>
[Tool]
public partial class CardLine : PanelContainer, ICardLocation
{
    // Found again when missing: a C# rebuild in the editor resets the fields of a node that is already ready
    HBoxNodeContainer? container;
    ColorRect? bg;
    Label? cardCount;
    HBoxNodeContainer Container => container ??= GetNode<HBoxNodeContainer>("%Container");
    ColorRect BG => bg ??= GetNode<ColorRect>("%BG");
    Label CardCount => cardCount ??= GetNode<Label>("%CardCount");

    List<CardContainer> Slots => Container.GetChildren<CardContainer>().ToList();

    /// <summary>
    /// How many cards it has room for; 0 is no limit. One more shows for a moment without harm (a bloomed member arrives
    /// before the one it bloomed from leaves), widening the line until a card leaves.
    /// </summary>
    [Export(PropertyHint.Range, "0, 20, 1, or_greater")]
    public int MaxCards { get; set { field = value; Render(); } } = 0;

    /// <summary>
    /// With MaxCards: how many of them have the room to lie sideways (rested), so turning cards never widens the line. When
    /// more do, the cards overlap to stay within it. 0: no room is kept, a card turned sideways widens the line.
    /// </summary>
    [Export(PropertyHint.Range, "0, 20, 1, or_greater")]
    public int RoomForRested { get; set { field = value; Render(); } }

    /// <summary>Shows how many cards it holds, over them.</summary>
    [Export]
    public bool ShowCount { get; set { field = value; Render(); } }

    /// <summary>Where the count is: in the middle, or in the top right corner.</summary>
    [Export]
    public CountPlace CountPlace { get; set { field = value; Render(); } }

    /// <summary>The count's text height.</summary>
    [Export(PropertyHint.Range, "8, 200, 1, or_greater")]
    public int CountFontSize { get; set { field = value; Render(); } } = 60;

    /// <summary>The count's own turn in degrees, on top of the line's: e.g. 90 in a line turned -90, so the number reads upright.</summary>
    [Export(PropertyHint.Range, "-180, 180, 90")]
    public float CountRotation { get; set { field = value; Render(); } }

    // Size of every card in the line; the line's height (and width, unless it overlaps) follows
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = SizeConstants.DefaultCardScale;

    // Gap between cards as a fraction of a card's width, so it follows CardScale
    // (e.g. -0.37 overlaps each card by 37%). A line without MaxCards starts from this and overlaps more when it must.
    [Export(PropertyHint.Range, "-0.95, 1.0, 0.01, or_greater")]
    public float Spacing { get; set { field = value; Render(); } } = 0;

    [Export]
    public bool Draggable { get; set { field = value; Render(); } } = false;

    [Export]
    public BoxContainer.AlignmentMode Alignment { get; set { field = value; Render(); } } = BoxContainer.AlignmentMode.Begin;

    [Export]
    public bool ShowBackground { get; set { field = value; Render(); } } = true;

    // The height it keeps when empty: a card at CardScale, plus this (the margins around the card row)
    [Export]
    public float EmptyHeightPadding { get; set { field = value; Render(); } } = 4;

    /// <summary>
    /// Only the last card, the one on top, shows its stats (icons and labels): for a line that overlaps its cards, where
    /// those sticking out of the cards beneath look messy (e.g. a damage zone).
    /// </summary>
    [Export]
    public bool StatsOnTopCardOnly { get; set { field = value; Render(); } }

    // Rotates every card 180 degrees
    [Export]
    public bool FlippedAppearance { get; set { field = value; Render(); } } = false;

    // Optional per-card veto on top of Draggable (e.g. intercepting units in the guard zone)
    public Predicate<Card>? CanDragCard { get; set { field = value; Render(); } } = null;

    // Which cards a drag aims from instead of moving them; none when null
    public Predicate<Card>? CanAimCard { get; set { field = value; Render(); } } = null;

    // What a drag of one of its cards picks up on its way; nothing when null
    public CardGathering? Gathering { get; set { field = value; Render(); } } = null;

    // Optional per-card border color (e.g. green for intercepting units in the guard zone)
    public Func<Card, Color?>? OutlineCard { get; set { field = value; Render(); } } = null;

    // Optional extra per-card setup, applied with the rest (e.g. shield values in the guard zone)
    public Action<Card>? DecorateCard { get; set { field = value; Render(); } } = null;

    /// <summary>
    /// Places the slots itself once they're laid out in the row, each time (e.g. a folded hand's fan); the row as it is when null.
    /// <see cref="Rearrange"/> runs it again.
    /// </summary>
    public Action<IReadOnlyList<CardContainer>>? ArrangeSlots { get; set { field = value; Rearrange(); } } = null;

    public void Rearrange()
    {
        if(IsNodeReady()) Container.QueueSort();
    }

    // Re-applies the line's card setup, e.g. after what DecorateCard reads changed
    public void Refresh()
    {
        Render();
    }

    [Export]
    public SleeveInfo SleeveInfo { get; set { field = value; Render(); } } = null!;

    public override void _Ready()
    {
        // The scene's sample cards are only for the editor
        if(!Engine.IsEditorHint()) foreach(var sample in Slots) RemoveSlot(sample);

        Container.ChildEnteredTree += OnContainerChildEntered;
        Container.ChildExitingTree += OnContainerChildExiting;
        Container.SortChildren += () => ArrangeSlots?.Invoke(Slots);
        foreach(var slot in Slots) SubscribeContainer(slot);
        Render();
    }

    // The overlap depends on the width
    public override void _Notification(int what)
    {
        if(what == NotificationResized && MaxCards == 0) Render();
        // After the container laid it out, which fills the line with it and resets its rotation
        if(what == NotificationSortChildren && IsNodeReady()) CountPlacing.Put(CardCount, this, CountPlace, CountRotation, drop: 0);
    }

    /// <summary>Adds <paramref name="card"/> at <paramref name="index"/>, the cards from there on moving one place right; after the others without an index.</summary>
    public void AddCard(Card card, int? index = null)
    {
        var count = Container.GetChildCount();
        // Presses beside its card are the line's
        var slot = new CardContainer { MouseFilter = MouseFilterEnum.Pass };
        Container.AddChild(slot);
        slot.AddCard(card);
        Container.MoveChild(slot, Math.Clamp(index ?? count, 0, count));
        Render();
    }

    /// <summary>Removes <paramref name="card"/> and frees its node; the cards after it close the gap.</summary>
    public void RemoveCard(CardBase card)
    {
        RemoveSlot(Slots.FirstOrDefault(slot => slot.HasCard && slot.CurrentCard!.CurrentCard.IsSame(card))
            ?? throw new InvalidOperationException($"{GetPath()} doesn't hold {card.Name}"));
        Render();
    }

    public void ClearCards()
    {
        foreach(var slot in Slots) RemoveSlot(slot);
        Render();
    }

    /// <summary>How <paramref name="card"/> is turned: standing or sideways (e.g. a rested member).</summary>
    public Orientation OrientationOf(Card card) => SlotOf(card).CardOrientation;

    /// <summary>Stands <paramref name="card"/> up or lays it sideways; its slot widens to fit it.</summary>
    public void Turn(Card card, Orientation orientation)
    {
        SlotOf(card).ChangeOrientation(orientation);
        if(RoomForRested > 0) Render();
    }

    private CardContainer SlotOf(Card card)
        => Slots.FirstOrDefault(slot => slot.CurrentCard.IsSame(card))
            ?? throw new InvalidOperationException($"{GetPath()} doesn't hold {card.Name}");

    private void RemoveSlot(CardContainer slot)
    {
        Container.RemoveChild(slot);
        slot.QueueFree();
    }

    // The line only talks to its containers; the containers (re)wire whichever
    // card they currently hold, so the line never tracks single cards
    private void OnContainerChildEntered(Node node)
    {
        if(node is CardContainer container)
        {
            SubscribeContainer(container);
            ConfigureContainer(container);
        }
    }

    private void OnContainerChildExiting(Node node)
    {
        if(node is CardContainer container)
        {
            container.CardAdded -= ApplyCardState;
            container.CardPressed -= OnCardPressed;
            container.CardLongPressed -= OnCardLongPressed;
            container.CardAiming -= OnCardAiming;
        }
    }

    private void SubscribeContainer(CardContainer container)
    {
        container.CardAdded += ApplyCardState;
        container.CardPressed += OnCardPressed;
        container.CardLongPressed += OnCardLongPressed;
        container.CardAiming += OnCardAiming;
    }

    // Applies the line's properties to a slot; the slot passes them on to its card
    private void ConfigureContainer(CardContainer container)
    {
        container.CardScale = CardScale;
        container.TakesPresses = true;
        container.FlippedAppearance = FlippedAppearance;
        container.SetSleeveInfo(SleeveInfo);
    }

    // Runs after the slot has applied its properties, both when a card arrives
    // and on every render
    private void ApplyCardState(Card card)
    {
        var slot = SlotOf(card);
        slot.Draggable = Draggable && CanDragCard?.Invoke(card) != false;
        slot.Aims = CanAimCard?.Invoke(card) == true;
        slot.Gathering = Gathering;
        card.Outline = OutlineCard?.Invoke(card);
        card.ShowsStats = !StatsOnTopCardOnly || Slots.LastOrDefault(slot => slot.HasCard)?.CurrentCard.IsSame(card) == true;
        DecorateCard?.Invoke(card);
    }

    private void Render()
    {
        if(!IsInsideTree() || !IsNodeReady()) return;

        Container.Alignment = Alignment;
        BG.Visible = ShowBackground;

        var slots = Slots;
        for(int i = 0; i < slots.Count; i++)
        {
            ConfigureContainer(slots[i]);
            if(slots[i].CurrentCard is { } card) ApplyCardState(card);
            // The editor's sample cards show the room there is
            if(Engine.IsEditorHint()) slots[i].Visible = MaxCards == 0 || i < MaxCards;
        }

        CardCount.Visible = ShowCount;
        CardCount.Text = slots.Count(slot => slot.HasCard).ToString();
        CardCount.AddThemeFontSizeOverride("font_size", CountFontSize);
        QueueSort();

        // After the containers are updated, since separation can depend on their sizes
        Container.RemoveThemeConstantOverride("separation");
        Container.AddThemeConstantOverride("separation", CalculateSeparation(slots));
        ReserveRoom();
        ZoneLayout.KeepCardHeight(this, CardScale, EmptyHeightPadding);
    }

    // The space between cards that fit, as Spacing says
    int NominalSeparation => Mathf.RoundToInt(Spacing * SizeConstants.CardDefaultSize.X * CardScale);

    // Without MaxCards, cards that don't fit overlap, so the first sits at the line's left edge and the last at its right edge
    private int CalculateSeparation(List<CardContainer> slots)
    {
        if(slots.Count < 2) return NominalSeparation;
        if(MaxCards > 0)
        {
            // One more than MaxCards is only passing, and may widen it
            if(RoomForRested == 0 || slots.Count > MaxCards) return NominalSeparation;
            return SeparationWithin(RoomWidth, slots);
        }

        // Panel and margin padding around the card row. GetMinimumSize, not GetCombinedMinimumSize: the combined one
        // includes custom_minimum_size, which would count the free space as padding, so the cards would never overlap
        // and the line would grow with every card instead
        var padding = GetMinimumSize().X - Container.GetCombinedMinimumSize().X;
        var availableWidth = Size.X - padding;
        return availableWidth <= 0 ? NominalSeparation : SeparationWithin(availableWidth, slots);
    }

    // As Spacing says, or less so the cards take no more than the width
    private int SeparationWithin(float availableWidth, List<CardContainer> slots)
    {
        var cardWidths = slots.Select(slot => slot.GetCombinedMinimumSize().X).ToList();
        var totalCardWidth = cardWidths.Sum();
        var gaps = slots.Count - 1;
        if(totalCardWidth + NominalSeparation * gaps <= availableWidth) return NominalSeparation;

        // Keep at least a sliver of each card visible
        var minSeparation = 1 - Mathf.FloorToInt(cardWidths.Min());
        return Mathf.Max(Mathf.FloorToInt((availableWidth - totalCardWidth) / gaps), minSeparation);
    }

    // A standing card's place in the row, in whole pixels like CardContainer's
    Vector2 SlotSize => (SizeConstants.CardDefaultSize * CardScale).Round();

    // With MaxCards the row is always as wide as that many cards, so the line's size doesn't change as it fills
    private void ReserveRoom()
    {
        if(MaxCards == 0)
        {
            Container.CustomMinimumSize = Vector2.Zero;
            return;
        }
        Container.CustomMinimumSize = new Vector2(Mathf.Max(RoomWidth, SlotSize.X), SlotSize.Y);
    }

    // With MaxCards: that many cards, RoomForRested of them sideways, each as wide as a card is tall. The row stays a standing card tall
    float RoomWidth
    {
        get
        {
            var sideways = Mathf.Min(RoomForRested, MaxCards);
            return sideways * SlotSize.Y + (MaxCards - sideways) * SlotSize.X + (MaxCards - 1) * NominalSeparation;
        }
    }

    private void OnCardLongPressed(Card card)
    {
        CardLongPressed?.Invoke(card);
    }

    private void OnCardAiming(Card card, AimStep step, Vector2 pointer) => CardAiming?.Invoke(card, step, pointer);

    private void OnCardPressed(Card card)
    {
        CardPressed?.Invoke(card);
    }

    public Card? FindCardNode(CardBase card)
    {
        return GetNonEmptyCards().FirstOrDefault(node => node.CurrentCard.IsSame(card));
    }

    public Transform2D GetCardTransform(CardBase? card)
    {
        var node = card is null ? null : FindCardNode(card);
        return node?.GetGlobalTransform() ?? GetNextSlotTransform();
    }

    // Where the next card added to this line would sit
    private Transform2D GetNextSlotTransform()
    {
        var slots = Slots;
        if(MaxCards == 0 || slots.Count >= MaxCards)
        {
            return slots.LastOrDefault()?.GetCardGlobalTransform() ?? CardPlacement.Centered(Container, CardScale);
        }

        // The cards there are plus the next one, placed by Alignment
        var free = Container.Size.X - ((slots.Count + 1) * SlotSize.X + slots.Count * NominalSeparation);
        var start = Alignment switch
        {
            BoxContainer.AlignmentMode.Center => free / 2,
            BoxContainer.AlignmentMode.End => free,
            _ => 0
        };
        var x = start + slots.Count * (SlotSize.X + NominalSeparation);
        return CardPlacement.Centered(Container.GetGlobalTransform() * new Transform2D(0, new Vector2(x, 0)),
            new Vector2(SlotSize.X, Container.Size.Y), CardScale, FlippedAppearance ? Mathf.Pi : 0);
    }

    public IEnumerable<Card> GetNonEmptyCards()
    {
        return Slots
            .Where(cont => cont.HasCard)
            .Select(cont => cont.CurrentCard!);
    }

    public event Action<Card>? CardPressed;
    public event Action<Card>? CardLongPressed;
    public event Action<Card, AimStep, Vector2>? CardAiming;
}
