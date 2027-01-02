using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.OnePiece.Bots;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using GdUnit4;

namespace ComponentTests.OnePiece;

/// <summary>What every game does with the shared code, in One Piece.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed class OnePieceGameTests : GameTestBase
{
    private static OnePieceGameSession BotGame() => new OnePieceSessionBuilder()
        .Player1(BonneyStarterDeckBot.Profile(), services => new BonneyStarterDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(YamatoStarterDeckBot.Profile(), services => new YamatoStarterDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session;

    [TestCase(Timeout = 60000)]
    public async Task EveryCardInPlayHasStats() => await EveryCardHasStats(BotGame(), session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new OnePiecePresentation(),
        card => card.Card is OnePieceUnitCard ? 1 + (card.Attached(OnePieceAttachments.Dons).Count > 0 ? 1 : 0) : 0);

    [TestCase(Timeout = 120000)]
    public async Task EveryAttackHasItsLines() => await EveryAttackIsDrawn(BotGame());

    [TestCase(Timeout = 60000)]
    public async Task TheBoardStartsBelowTheCamera() => await StartsBelowTheCamera("res://Games/OnePiece/Board/OnePieceInputProvider.tscn");
}
