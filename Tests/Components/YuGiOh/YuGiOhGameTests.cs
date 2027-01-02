using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;
using GdUnit4;

namespace ComponentTests.YuGiOh;

/// <summary>What every game does with the shared code, in YuGiOh.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed class YuGiOhGameTests : GameTestBase
{
    private static YuGiOhGameSession BotGame() => new YuGiOhSessionBuilder()
        .Player1(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services => new ExosisterTacticalTryDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services => new ExosisterTacticalTryDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session;

    [TestCase(Timeout = 60000)]
    public async Task EveryCardInPlayHasStats() => await EveryCardHasStats(BotGame(), session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new YuGiOhPresentation(), card => card.Card switch
        {
            YuGiOhLinkMonsterCard => 2 + Icons(card.Card),
            YuGiOhMonsterCard => 3 + Icons(card.Card),
            _ => Icons(card.Card),
        });

    [TestCase(Timeout = 120000)]
    public async Task EveryAttackHasItsLines() => await EveryAttackIsDrawn(BotGame());

    [TestCase(Timeout = 60000)]
    public async Task TheBoardStartsBelowTheCamera() => await StartsBelowTheCamera("res://Games/YuGiOh/Board/YuGiOhInputProvider.tscn");

    [TestCase(Timeout = 60000)]
    public async Task EveryAnimationPlays() => await PlaysEverything("YuGiOh");

    // Its Attribute (or spell, or trap) and its property
    private static int Icons(CardBase card) => new[] { YuGiOhIcons.AttributeOf(card), YuGiOhIcons.PropertyOf(card) }.Count(icon => icon is not null);
}
