using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

// A line of MaxCards slots. It always takes the room of MaxCards cards, but only filled
// slots show, so Alignment places the cards within that room (e.g. centered). Each card
// stands or lies sideways on its own (Turn).
// The filled slots always come first, in the order of their cards, the empty ones after them: a card
// never changes slot, its slot moves (to its place when it arrives, to the end once it's gone).
// With RoomForRested, the room is that of MaxCards cards lying sideways, so resting cards never
// widen the line; standing cards still sit side by side, the room left over around them.
[Tool]
public partial class CardLineStatic : CardLine
{
    /// <summary>How many slots it has; 0 takes the slots its scene has.</summary>
    [Export]
    public int MaxCards { get; set { field = value; FitSlots(); Render(); } } = 0;

    /// <summary>The line keeps the room of MaxCards sideways (rested) cards, so turning cards never widens it.</summary>
    [Export]
    public bool RoomForRested { get; set { field = value; Render(); } }

    private List<CardContainer> Slots => Container.GetChildren<CardContainer>().ToList();

    protected override void OnComponentsSet()
    {
        if(MaxCards == 0) MaxCards = Slots.Count;
        else FitSlots();
    }

    /// <summary>
    /// Adds <paramref name="card"/> at <paramref name="index"/>, the cards from there on moving one place right (e.g. a
    /// bloomed member taking the place of the one it bloomed from); after the others without an index. A full line takes
    /// it in an extra slot for a moment, since a card can arrive before the one it replaces leaves: the extra slot goes
    /// once a card leaves.
    /// </summary>
    public void AddCard(Card card, int? index = null)
    {
        var slots = Slots;
        var filled = slots.Count(slot => slot.HasCard);
        var slot = slots.FirstOrDefault(slot => !slot.HasCard);
        if(slot is null)
        {
            slot = new CardContainer();
            Container.AddChild(slot);
        }

        slot.AddCard(card);
        Container.MoveChild(slot, Math.Clamp(index ?? filled, 0, filled));
        Render();
    }

    /// <summary>Removes <paramref name="card"/> and frees its node; the cards after it close the gap.</summary>
    public void RemoveCard(CardBase card)
    {
        var slot = Slots.FirstOrDefault(slot => slot.HasCard && ReferenceEquals(slot.CurrentCard!.CurrentCard, card))
            ?? throw new InvalidOperationException($"{GetPath()} doesn't hold {card.Name}");
        slot.RemoveCardAndFree();
        slot.ChangeOrientation(Orientation.VERTICAL);

        if(Container.GetChildCount() > MaxCards) RemoveSlot(slot);
        else Container.MoveChild(slot, -1);
        Render();
    }

    public void ClearCards()
    {
        foreach(var slot in Slots)
        {
            slot.RemoveCardAndFree();
            slot.ChangeOrientation(Orientation.VERTICAL);
        }
        FitSlots();
        Render();
    }

    /// <summary>How <paramref name="card"/> is turned: standing or sideways (e.g. a rested member).</summary>
    public Orientation OrientationOf(Card card) => SlotOf(card).CardOrientation;

    /// <summary>Stands <paramref name="card"/> up or lays it sideways; its slot widens to fit it.</summary>
    public void Turn(Card card, Orientation orientation) => SlotOf(card).ChangeOrientation(orientation);

    private CardContainer SlotOf(Card card)
        => Slots.FirstOrDefault(slot => ReferenceEquals(slot.CurrentCard, card))
            ?? throw new InvalidOperationException($"{GetPath()} doesn't hold {card.Name}");

    // Makes the line have MaxCards slots
    private void FitSlots()
    {
        if(!IsInsideTree() || !IsNodeReady()) return;

        var slots = Slots;
        // Adding/removing nodes in the edited scene bypasses the editor's
        // ownership and undo tracking, so only do it at runtime; the editor
        // shows the first MaxCards slots instead
        if(Engine.IsEditorHint())
        {
            for(int i = 0; i < slots.Count; i++) slots[i].Visible = i < MaxCards;
            return;
        }

        for(int i = slots.Count; i < MaxCards; i++) Container.AddChild(new CardContainer());
        foreach(var extra in slots.Skip(MaxCards)) RemoveSlot(extra);
    }

    private void RemoveSlot(CardContainer slot)
    {
        Container.RemoveChild(slot);
        slot.QueueFree();
    }

    protected override void RenderCore()
    {
        base.RenderCore();
        ShowFilledSlots();
        ReserveRoom();
    }

    // Empty slots take no room, so the cards line up by Alignment instead of
    // always starting at the first slot. The editor keeps showing every slot.
    private void ShowFilledSlots()
    {
        if(Engine.IsEditorHint()) return;
        foreach(var slot in Slots) slot.Visible = slot.HasCard;
    }

    // The row is always as wide as MaxCards cards, so the zone's size doesn't change as it fills
    private void ReserveRoom()
    {
        var slot = Slots.FirstOrDefault();
        if(slot is null || MaxCards == 0)
        {
            Container.CustomMinimumSize = Vector2.Zero;
            return;
        }

        var size = slot.GetCombinedMinimumSize();
        var card = SizeConstants.CardDefaultSize * CardScale;
        // A sideways card is as wide as a card is tall; the row stays a standing card tall
        var each = RoomForRested ? Mathf.Max(card.X, card.Y) : size.X;
        var height = RoomForRested ? Mathf.Max(size.Y, card.Y) : size.Y;
        var width = MaxCards * each + (MaxCards - 1) * CalculateSeparation();
        Container.CustomMinimumSize = new Vector2(Mathf.Max(width, size.X), height);
    }

    // Where the next card lands once it's shown: the filled cards plus it, placed by Alignment
    // (the empty slot itself is hidden, so it has no place of its own yet)
    protected override Transform2D GetNextSlotTransform()
    {
        var slots = Slots;
        var filled = slots.Count(slot => slot.HasCard);
        var next = slots.FirstOrDefault(slot => !slot.HasCard);
        if(next is null) return base.GetNextSlotTransform();

        var size = next.GetCombinedMinimumSize();
        var separation = CalculateSeparation();
        var count = filled + 1;
        var free = Container.Size.X - (count * size.X + (count - 1) * separation);
        var start = Alignment switch
        {
            BoxContainer.AlignmentMode.Center => free / 2,
            BoxContainer.AlignmentMode.End => free,
            _ => 0
        };
        var x = start + filled * (size.X + separation);
        return next.GetCardGlobalTransformAt(new Rect2(x, 0, size.X, Container.Size.Y));
    }
}
