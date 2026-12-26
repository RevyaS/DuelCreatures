using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;

/// <summary>Everything One Piece's strategies and prompts work with: what every game has (GameInput) and where its cards are.</summary>
public sealed class OnePieceInput(OnePieceInputProvider player, OnePieceCardTags cardTags)
    : GameInput<OnePieceInputProvider, OnePieceGameSession, OnePiecePlayArea, OnePieceBoardView>(player)
{
    /// <summary>The tag of the place holding <paramref name="card"/>, either player's; null when none does.</summary>
    public CardTag? TagOf(CardBase card) => cardTags.For(card, PlayArea) ?? cardTags.For(card, OpponentPlayArea);

    /// <summary>Whether <paramref name="card"/> is a Leader, a Character or a Stage in play, either player's.</summary>
    public bool OnField(CardBase card) => new[] { PlayArea, OpponentPlayArea }.Any(area => area.CardsInPlay.Any(inPlay => inPlay.Card.IsSame(card)))
        && card is not OnePieceDonCard;
}
