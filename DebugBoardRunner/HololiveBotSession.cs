using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using ArC.CardGames.Setup;

/// <summary>Debug only: two Todoroki Hajime starter deck bots play a whole Hololive game (see BotSessionScreen). Run it with F6.</summary>
public partial class HololiveBotSession : BotSessionScreen<HololiveGameSession, HololivePlayArea, HololiveBoardView, HololiveInputProvider>
{
    protected override HololiveGameSession Build() => new HololiveSessionBuilder()
        // .Player1(new(HajimeStarterDeckBot.Deck), services =>
        //     new HajimeStarterDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player1(new(TokinoSoraDeckBot.Deck), services =>
            new TokinoSoraDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(AZKiDeckBot.Deck), services =>
            new AZKiDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        // .Player2(new(HajimeStarterDeckBot.Deck), services =>
        //     new HajimeStarterDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .WithLogger(new GodotLogger())
        .Build().Session;

    protected override BoardSleeves Sleeves => BoardSleeves.Defaults<HololiveCard>();
}