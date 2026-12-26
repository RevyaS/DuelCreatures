using ArC.CardGames.OnePiece;

/// <summary>One Piece's tab: the starter decks and the profile's decks.</summary>
public partial class OnePieceTab : PickingGameTab<OnePieceDeckBuilder, OnePieceOpponentType>
{
    protected override DeckGame<OnePieceDeckBuilder> Game => Data.Decks.OnePiece;
    protected override OnePieceOpponentType RandomOpponent() => OnePieceOpponents.Random();
    protected override void Play(DeckChoice<OnePieceDeckBuilder> deck, OnePieceOpponentType opponent) => GUIManager.Get(this).PlayOnePieceGame(deck, opponent);
}
