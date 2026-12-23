using ArC.CardGames.Bots;
using ArC.CardGames.Setup;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.WeissSchwarz.Bots;

/// <summary>Debug only: two NIKKE trial deck bots play a whole Weiss Schwarz game (see BotSessionScreen). Run it with F6.</summary>
public partial class WeissSchwarzBotSession : BotSessionScreen<WeissSchwarzGameSession, WeissSchwarzServices, WeissSchwarzPlayArea, WeissSchwarzBoardView, WeissSchwarzInputProvider, WeissSchwarzCard>
{
    protected override SessionSetup<WeissSchwarzGameSession, WeissSchwarzServices> Build() => new WeissSchwarzSessionBuilder()
        .Player1(new(NikkeTrialDeckBot.NikkeTrialDeck), services =>
            new NikkeTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(NikkeTrialDeckBot.NikkeTrialDeck), services =>
            new NikkeTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .WithLogger(new GodotLogger())
        .Build();
}
