using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>A Hololive game against a deck bot (HololiveOpponents; see GameSessionScreen).</summary>
public partial class HololiveSession : GameSessionScreen<HololiveGameSession, HololivePlayArea, HololiveBoardView, HololiveInputProvider>
{
    // Set by the main screen before the scene enters the tree; the defaults are for running the scene alone (F6)
    DeckChoice<HololiveDeckBuilder> playerDeck = new("Todoroki Hajime (hSD05)", () => HololiveDeckFactory.TodorokiHajime_SD05);
    HololiveOpponentType opponent = HololiveOpponents.Random();

    public void Initialize(DeckChoice<HololiveDeckBuilder> playerDeck, HololiveOpponentType opponent)
    {
        this.playerDeck = playerDeck;
        this.opponent = opponent;
    }

    protected override HololiveGameSession Build(IPlayerInput player)
        => new HololiveSessionBuilder()
            .Player1(new(playerDeck.Build()), _ => player)
            .Player2(HololiveOpponents.ProfileOf(opponent), services => HololiveOpponents.Create(opponent, Difficulty, services))
            .WithLogger(new GodotLogger())
            .Build().Session;

    protected override BoardSleeves SleevesFrom(PlayerSleeves sleeves) => sleeves.ForBoard<HololiveCard>();

    // The same deck again, against a random opponent
    protected override void PlayNextGame() => GUIManager.Get(this).PlayHololiveGame(playerDeck, HololiveOpponents.Random());

    protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() => DataManager.Get(this).Decks.Choices(DataManager.Get(this).Decks.Hololive)
        .Select(deck => new ChoiceDialog.Choice(deck.Label, () => GUIManager.Get(this).PlayHololiveGame(deck, HololiveOpponents.Random()), !deck.Playable));
}
