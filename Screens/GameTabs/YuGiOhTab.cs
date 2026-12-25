using ArC.CardGames.YuGiOh;

/// <summary>YuGiOh's tab: the trial decks and the profile's.</summary>
public partial class YuGiOhTab : PickingGameTab<YuGiOhDeckBuilder, YuGiOhOpponentType>
{
    protected override DeckGame<YuGiOhDeckBuilder> Game => Data.Decks.YuGiOh;
    protected override YuGiOhOpponentType RandomOpponent() => YuGiOhOpponents.Random();
    protected override void Play(DeckChoice<YuGiOhDeckBuilder> deck, YuGiOhOpponentType opponent) => GUIManager.Get(this).PlayYuGiOhGame(deck.Build(), opponent);
}
