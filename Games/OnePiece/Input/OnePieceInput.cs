using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;

/// <summary>Everything One Piece's strategies and prompts work with: what every game has (GameInput), its own screen, and where its cards are.</summary>
public sealed class OnePieceInput(OnePieceInputProvider player, OnePieceCounterView counterView, OnePieceCardTags cardTags)
    : GameInput<OnePieceInputProvider, OnePieceGameSession, OnePiecePlayArea, OnePieceBoardView>(player)
{
    /// <summary>The counter step's screen.</summary>
    public OnePieceCounterView CounterView => counterView;
    public OnePieceCardTags CardTags => cardTags;

    /// <summary>The tag of the place holding <paramref name="card"/>, either player's; null when none does.</summary>
    public CardTag? TagOf(CardBase card) => cardTags.For(card, PlayArea) ?? cardTags.For(card, OpponentPlayArea);

    /// <summary>Whether <paramref name="card"/> is a Leader, a Character or a Stage in play, either player's.</summary>
    public bool OnField(CardBase card) => new[] { PlayArea, OpponentPlayArea }.Any(area => area.CardsInPlay.Any(inPlay => inPlay.Card.IsSame(card)))
        && card is not OnePieceDonCard;

    /// <summary>A card's name without its number, which ArC adds to tell apart the cards of one character.</summary>
    public static string NameOf(CardBase card)
        => card is OnePieceCard { CardNumber: var number } && card.Name.EndsWith($"-{number}") ? card.Name[..^(number.Length + 1)] : card.Name;

    /// <summary>
    /// A card the player dropped, back where it is: the drop hid it until it moved, but the play was taken back.
    /// </summary>
    public void TakeBack(CardBase card, ICardSpace zone)
    {
        if(ViewOf(zone).FindCardNode(card) is { } node) node.CurrentlyDragged = false;
    }
}
