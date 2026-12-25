using ArC.CardGames.Hololive;

/// <summary>Hololive's tab: the trial decks and the profile's.</summary>
public partial class HololiveTab : PickingGameTab<HololiveDeckBuilder, HololiveOpponentType>
{
    protected override DeckGame<HololiveDeckBuilder> Game => Data.Decks.Hololive;
    protected override HololiveOpponentType RandomOpponent() => HololiveOpponents.Random();
    protected override void Play(DeckChoice<HololiveDeckBuilder> deck, HololiveOpponentType opponent) => GUIManager.Get(this).PlayHololiveGame(deck, opponent);
}
