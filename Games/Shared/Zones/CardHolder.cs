using System;
using System.Collections.Generic;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// Shows cards in the card line its scene holds (%Cards, which has the layout's settings: size, spacing, room). Changing
/// the cards is only for subclasses, one per source: <see cref="CardDisplay"/> shows any cards it's given,
/// <see cref="ZoneView"/> only what its ArC zone holds.
/// </summary>
public abstract partial class CardHolder : PanelContainer, ICardLocation
{
    CardLine? cards;
    protected CardLine Cards => cards ??= GetNode<CardLine>("%Cards");

    /// <summary>How many cards it has room for (the card line's setting); null without a limit.</summary>
    public int? Capacity => Cards.MaxCards == 0 ? null : Cards.MaxCards;

    public Card? FindCardNode(CardBase card) => Cards.FindCardNode(card);

    public Transform2D GetCardTransform(CardBase? card) => Cards.GetCardTransform(card);

    /// <summary>Extra setup for each card's node (e.g. shields on guardians), run whenever the line renders; <see cref="Refresh"/> runs it again.</summary>
    public void Decorate(Action<Card>? decorate) => Cards.DecorateCard = decorate;

    public void Refresh() => Cards.Refresh();

    /// <summary>Places the cards' slots itself after each layout (<see cref="CardLine.ArrangeSlots"/>); null for the plain row.</summary>
    public void ArrangeSlots(Action<IReadOnlyList<CardContainer>>? arrange) => Cards.ArrangeSlots = arrange;

    /// <summary>Lays the cards out again.</summary>
    public void Rearrange() => Cards.Rearrange();

    /// <summary>Shows exactly <paramref name="shown"/>, as each is turned.</summary>
    protected void Render(IEnumerable<CardSnapshot> shown)
    {
        Cards.ClearCards();
        foreach(var card in shown) Place(card);
    }

    /// <summary>Adds <paramref name="card"/> at <paramref name="index"/>, or after the others without one.</summary>
    protected void Place(CardSnapshot card, int? index = null)
    {
        var node = ZonePresentation.CreateNode(card);
        Cards.AddCard(node, index);
        Cards.Turn(node, card.Orientation);
    }
}
