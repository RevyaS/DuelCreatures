using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;

/// <summary>
/// Shows any cards it's given, once or again whenever they change (e.g. outside a game). More than it has room for is an
/// error, not a broken layout. For an ArC zone use a <see cref="ZoneView"/>.
/// </summary>
public partial class CardDisplay : CardHolder
{
    public event Action<CardBase>? CardPressed;
    public event Action<CardBase>? CardLongPressed;

    public override void _Ready()
    {
        Cards.CardPressed += node => CardPressed?.Invoke(node.CurrentCard);
        Cards.CardLongPressed += node => CardLongPressed?.Invoke(node.CurrentCard);
    }

    public void Show(IEnumerable<CardSnapshot> cards)
    {
        var shown = cards.ToList();
        if(shown.Count > Capacity) throw new InvalidOperationException($"{GetPath()} has room for {Capacity} cards, {shown.Count} were given");
        Render(shown);
    }

    /// <summary>Shows <paramref name="cards"/> standing and face up.</summary>
    public void Show(IEnumerable<CardBase> cards) => Show(cards.Select(card => new CardSnapshot(card, Facing.UP)));
}
