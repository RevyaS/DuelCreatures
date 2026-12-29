using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;

/// <summary>Debug only: two Exosister bots play a whole YuGiOh game (see BotSessionScreen). Run it with F6.</summary>
public partial class YuGiOhBotSession : BotSessionScreen<YuGiOhGameSession, YuGiOhPlayArea, YuGiOhBoardView, YuGiOhInputProvider>
{
    protected override YuGiOhGameSession Build() => new YuGiOhSessionBuilder()
        .Player1(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services =>
            new ExosisterTacticalTryDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services =>
            new ExosisterTacticalTryDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .WithLogger(new GodotLogger())
        .Build().Session;

    protected override BoardSleeves Sleeves => BoardSleeves.Defaults<YuGiOhCard>();
}