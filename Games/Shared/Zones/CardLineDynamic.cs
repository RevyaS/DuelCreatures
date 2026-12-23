using System;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

[Tool]
public partial class CardLineDynamic : CardLine
{
    public override void _Notification(int what)
    {
        if(what == NotificationResized)
        {
            Render();
        }
    }

    // Overlaps cards when they don't fit, so the first card sits at the left edge
    // and the last card at the right edge of this line's width
    protected override int CalculateSeparation()
    {
        var baseSeparation = base.CalculateSeparation();

        var containers = Container.GetChildren<CardContainer>().ToList();
        if(containers.Count < 2) return baseSeparation;

        var availableWidth = GetAvailableCardWidth();
        if(availableWidth <= 0) return baseSeparation;

        var cardWidths = containers.Select(container => container.GetCombinedMinimumSize().X).ToList();
        var totalCardWidth = cardWidths.Sum();
        var gaps = containers.Count - 1;

        if(totalCardWidth + baseSeparation * gaps <= availableWidth) return baseSeparation;

        // Spread the overlap evenly across every gap
        var separation = Mathf.FloorToInt((availableWidth - totalCardWidth) / gaps);

        // Keep at least a sliver of each card visible
        var minSeparation = 1 - Mathf.FloorToInt(cardWidths.Min());
        return Mathf.Max(separation, minSeparation);
    }

    private float GetAvailableCardWidth()
    {
        // Panel and margin padding around the card row. GetMinimumSize, not GetCombinedMinimumSize: the combined one
        // includes custom_minimum_size (e.g. a hand's 1080), which would count the free space as padding, so the cards
        // would never overlap and the line would grow with every card instead
        var padding = GetMinimumSize().X - Container.GetCombinedMinimumSize().X;
        return Size.X - padding;
    }

    public void AddCard(Card card)
    {
        CardContainer cardContainer = new();
        Container.AddChild(cardContainer);
        cardContainer.AddCard(card);
        Render();
    }

    /// <summary>Removes <paramref name="card"/> with its slot, and frees both.</summary>
    public void RemoveCard(CardBase card)
    {
        ContainerNodeManager.ApplyToChildren<CardContainer>((child) =>
        {
            if(ReferenceEquals(child.CurrentCard?.CurrentCard, card))
            {
                RemoveSlot(child);
            }
        });

        Render();
    }

    private void RemoveSlot(CardContainer slot)
    {
        Container.RemoveChild(slot);
        slot.QueueFree();
    }

    public void ClearCards()
    {
        ContainerNodeManager.ApplyToChildren<CardContainer>(RemoveSlot);
        Render();
    }
}
