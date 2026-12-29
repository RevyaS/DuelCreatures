using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;

/// <summary>Debug only: the Royal Paladin and Kagero trial deck bots play a whole Vanguard game (see BotSessionScreen). Run it with F6.</summary>
public partial class VanguardBotSession : BotSessionScreen<VanguardGameSession, VanguardPlayArea, VanguardBoardView, VanguardInputProvider>
{
    protected override VanguardGameSession Build() => new VanguardSessionBuilder()
        .Player1(new(RoyalPaladinTrialDeckBot.Deck), services =>
            new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(KageroTrialDeckBot.Deck), services =>
            new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .WithLogger(new GodotLogger())
        .Build().Session;

    protected override BoardSleeves Sleeves => BoardSleeves.Defaults<VanguardCard>();
}