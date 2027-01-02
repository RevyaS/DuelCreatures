using System.Threading.Tasks;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Stats;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;

namespace ComponentTests.Vanguard;

/// <summary>What every game does with the shared code, in Vanguard.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed class VanguardGameTests : GameTestBase
{
    private static VanguardGameSession BotGame() => new VanguardSessionBuilder()
        .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session;

    [TestCase(Timeout = 60000)]
    public async Task EveryCardInPlayHasStats() => await EveryCardHasStats(BotGame(), session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new VanguardPresentation(), card => StatService.ValueOf(card, VanguardStats.Critical) > 1 ? 3 : 2);

    [TestCase(Timeout = 120000)]
    public async Task EveryAttackHasItsLines() => await EveryAttackIsDrawn(BotGame());

    [TestCase(Timeout = 60000)]
    public async Task TheBoardStartsBelowTheCamera() => await StartsBelowTheCamera("res://Games/Vanguard/Board/VanguardInputProvider.tscn");

    [TestCase(Timeout = 60000)]
    public async Task EveryAnimationPlays() => await PlaysEverything("Vanguard");
}
