using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Setup;
using ArC.CardGames.WeissSchwarz;

/// <summary>A Weiss Schwarz game against a bot (see GameSessionScreen).</summary>
public partial class WeissSchwarzSession : GameSessionScreen<WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView, WeissSchwarzInputProvider>
{
    // Set by the main screen before the scene enters the tree; the defaults are for running the scene alone (F6)
    DeckChoice<WeissSchwarzDeckBuilder> playerDeck = new("NIKKE Trial Deck", () => WeissSchwarzDeckFactory.NIKKETrialDeck);
    WeissSchwarzOpponentType opponent = WeissSchwarzOpponents.Random();

    public void Initialize(DeckChoice<WeissSchwarzDeckBuilder> playerDeck, WeissSchwarzOpponentType opponent)
    {
        this.playerDeck = playerDeck;
        this.opponent = opponent;
    }

    protected override WeissSchwarzGameSession Build(IPlayerInput player)
        => new WeissSchwarzSessionBuilder()
            .Player1(new(playerDeck.Build()), _ => player)
            .Player2(new(WeissSchwarzOpponents.DeckOf(opponent)), services => WeissSchwarzOpponents.Create(opponent, Difficulty, services))
            .WithLogger(new GodotLogger())
            .Build().Session;

    protected override BoardSleeves SleevesFrom(PlayerSleeves sleeves) => sleeves.ForBoard<WeissSchwarzCard>();

    protected override void PlayNextGame() => GUIManager.Get(this).PlayWeissSchwarzGame(playerDeck, WeissSchwarzOpponents.Random());

    protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() => DataManager.Get(this).Decks.Choices(DataManager.Get(this).Decks.WeissSchwarz)
        .Select(deck => new ChoiceDialog.Choice(deck.Label, () => GUIManager.Get(this).PlayWeissSchwarzGame(deck, WeissSchwarzOpponents.Random()), !deck.Playable));
}
