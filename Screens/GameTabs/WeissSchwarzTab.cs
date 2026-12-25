using ArC.CardGames.WeissSchwarz;

/// <summary>Weiss Schwarz's tab: the trial deck and the profile's decks.</summary>
public partial class WeissSchwarzTab : PickingGameTab<WeissSchwarzDeckBuilder, WeissSchwarzOpponentType>
{
    protected override DeckGame<WeissSchwarzDeckBuilder> Game => Data.Decks.WeissSchwarz;
    protected override WeissSchwarzOpponentType RandomOpponent() => WeissSchwarzOpponents.Random();
    protected override void Play(DeckChoice<WeissSchwarzDeckBuilder> deck, WeissSchwarzOpponentType opponent) => GUIManager.Get(this).PlayWeissSchwarzGame(deck, opponent);
}
