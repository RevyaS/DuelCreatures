using ArC.CardGames.Setup;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.WeissSchwarz.Bots;

/// <summary>Debug only: two NIKKE trial deck bots play a whole Weiss Schwarz game (see BotSessionScreen). Run it with F6.</summary>
public partial class WeissSchwarzBotSession : BotSessionScreen<WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView, WeissSchwarzInputProvider>
{
    protected override WeissSchwarzGameSession Build() => new WeissSchwarzSessionBuilder()
        .Player1(new(BrownDust2TrialDeckBot.Deck), services =>
            new BrownDust2TrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(BrownDust2TrialDeckBot.Deck), services =>
            new BrownDust2TrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .WithLogger(new GodotLogger())
        .Build().Session;

    protected override BoardSleeves Sleeves => BoardSleeves.Defaults<WeissSchwarzCard>();
}
