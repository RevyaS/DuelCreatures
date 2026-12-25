using ArC.CardGames.Vanguard;

/// <summary>Vanguard's tab: the profile's decks, or the trial decks when no profile is loaded.</summary>
public partial class VanguardTab : PickingGameTab<VanguardDeckBuilder, VanguardOpponentType>
{
    protected override DeckGame<VanguardDeckBuilder> Game => Data.Decks.Vanguard;
    protected override VanguardOpponentType RandomOpponent() => VanguardOpponents.Random();
    protected override void Play(DeckChoice<VanguardDeckBuilder> deck, VanguardOpponentType opponent) => GUIManager.Get(this).PlayVanguardGame(deck.Build(), opponent);
}
