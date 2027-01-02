using System.Threading.Tasks;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Stats;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.WeissSchwarz.Bots;
using GdUnit4;

namespace ComponentTests.WeissSchwarz;

/// <summary>What every game does with the shared code, in Weiss Schwarz.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed class WeissSchwarzGameTests : GameTestBase
{
    private static WeissSchwarzGameSession BotGame() => new WeissSchwarzSessionBuilder()
        .Player1(new(NikkeTrialDeckBot.Deck), services => new NikkeTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(NikkeTrialDeckBot.Deck), services => new NikkeTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session;

    [TestCase(Timeout = 60000)]
    public async Task EveryCardInPlayHasStats() => await EveryCardHasStats(BotGame(), session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new WeissSchwarzPresentation(), card => card.Card is WeissSchwarzCharacterCard ? 2 + StatService.ValueOf(card, WeissSchwarzStats.Soul) : 0);

    [TestCase(Timeout = 120000)]
    public async Task EveryAttackHasItsLines() => await EveryAttackIsDrawn(BotGame());

    [TestCase(Timeout = 60000)]
    public async Task TheBoardStartsBelowTheCamera() => await StartsBelowTheCamera("res://Games/WeissSchwarz/Board/WeissSchwarzInputProvider.tscn");

    [TestCase(Timeout = 60000)]
    public async Task EveryAnimationPlays() => await PlaysEverything("Weiss Schwarz");
}
