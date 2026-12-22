using ArC.CardGames.Predefined.Common;
using Godot;

/// <summary>A player's hand: a card coming from a deck is drawn (<see cref="CardMoves.DeckToHand"/>), whatever the reason it moved.</summary>
[Tool]
public partial class HandZone : CardLineDynamicBound
{
    protected override CardMove MoveFrom(ICardLocation? source, CardMove move)
        => source is IZoneView { Space: Deck } ? CardMoves.DeckToHand : move;
}
