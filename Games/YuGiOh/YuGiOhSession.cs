using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;

/// <summary>A YuGiOh game against a bot (see GameSessionScreen).</summary>
public partial class YuGiOhSession : GameSessionScreen<YuGiOhGameSession, YuGiOhPlayArea, YuGiOhBoardView, YuGiOhInputProvider>
{
    // Set by the main screen before the scene enters the tree; the defaults are for running the scene alone (F6)
    YuGiOhDeckBuilder playerDeck = YuGiOhDeckFactory.ExosisterTacticalTryDeck;
    YuGiOhOpponentType opponent = YuGiOhOpponentType.ExosisterTacticalTryDeckBot;

    public void Initialize(YuGiOhDeckBuilder playerDeck, YuGiOhOpponentType opponent)
    {
        this.playerDeck = playerDeck;
        this.opponent = opponent;
    }

    protected override YuGiOhGameSession Build(IPlayerInput player)
        => new YuGiOhSessionBuilder()
            .Player1(new(playerDeck), _ => player)
            .Player2(new(YuGiOhOpponents.DeckOf(opponent)), services => YuGiOhOpponents.Create(opponent, Difficulty, services))
            .WithLogger(new GodotLogger())
            .Build().Session;

    protected override BoardSleeves SleevesFrom(PlayerSleeves sleeves) => sleeves.ForBoard<YuGiOhCard>();

    protected override void PlayNextGame() => GUIManager.Get(this).PlayYuGiOhGame(playerDeck, YuGiOhOpponents.Random());

    protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() => DataManager.Get(this).Decks.Choices(DataManager.Get(this).Decks.YuGiOh)
        .Select(deck => new ChoiceDialog.Choice(deck.Label, () => GUIManager.Get(this).PlayYuGiOhGame(deck.Build(), YuGiOhOpponents.Random()), !deck.Playable));
}
