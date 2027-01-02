using System.Threading.Tasks;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using GdUnit4;

namespace ComponentTests.Hololive;

/// <summary>What every game does with the shared code, in Hololive.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed class HololiveGameTests : GameTestBase
{
    private static HololiveGameSession BotGame() => new HololiveSessionBuilder()
        .Player1(TokinoSoraDeckBot.Profile(), services => new TokinoSoraDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(AZKiDeckBot.Profile(), services => new AZKiDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session;

    [TestCase(Timeout = 60000)]
    public async Task EveryCardInPlayHasStats() => await EveryCardHasStats(BotGame(), session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new HololivePresentation(), card => card.Card is HololiveMemberCard ? 3 : 0);

    [TestCase(Timeout = 120000)]
    public async Task EveryAttackHasItsLines() => await EveryAttackIsDrawn(BotGame());

    [TestCase(Timeout = 60000)]
    public async Task TheBoardStartsBelowTheCamera() => await StartsBelowTheCamera("res://Games/Hololive/Board/HololiveInputProvider.tscn");

    [TestCase(Timeout = 60000)]
    public async Task EveryAnimationPlays() => await PlaysEverything("Hololive");
}
