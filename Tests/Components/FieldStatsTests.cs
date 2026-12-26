using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using ArC.CardGames.OnePiece;
using ArC.CardGames.OnePiece.Bots;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Stats;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.WeissSchwarz.Bots;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;
using GdUnit4;
using static ComponentTestBase;

/// <summary>In a game between bots, every card in play has the stats its game's slots show.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class FieldStatsTests
{
    const int MostPhases = 60;

    [TestCase(Timeout = 60000)]
    public async Task Vanguard() => await EveryCardHasStats(new VanguardSessionBuilder()
        .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session, session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new VanguardPresentation(), card => StatService.ValueOf(card, VanguardStats.Critical) > 1 ? 3 : 2);

    [TestCase(Timeout = 60000)]
    public async Task YuGiOh() => await EveryCardHasStats(new YuGiOhSessionBuilder()
        .Player1(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services => new ExosisterTacticalTryDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services => new ExosisterTacticalTryDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session, session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new YuGiOhPresentation(), card => card.Card switch
        {
            YuGiOhLinkMonsterCard => 2 + Icons(card.Card),
            YuGiOhMonsterCard => 3 + Icons(card.Card),
            _ => Icons(card.Card),
        });

    [TestCase(Timeout = 60000)]
    public async Task Hololive() => await EveryCardHasStats(new HololiveSessionBuilder()
        .Player1(TokinoSoraDeckBot.Profile(), services => new TokinoSoraDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(AZKiDeckBot.Profile(), services => new AZKiDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session, session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new HololivePresentation(), card => card.Card is HololiveMemberCard ? 3 : 0);

    [TestCase(Timeout = 60000)]
    public async Task WeissSchwarz() => await EveryCardHasStats(new WeissSchwarzSessionBuilder()
        .Player1(new(NikkeTrialDeckBot.NikkeTrialDeck), services => new NikkeTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(NikkeTrialDeckBot.NikkeTrialDeck), services => new NikkeTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session, session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new WeissSchwarzPresentation(), card => card.Card is WeissSchwarzCharacterCard ? 2 + StatService.ValueOf(card, WeissSchwarzStats.Soul) : 0);

    [TestCase(Timeout = 60000)]
    public async Task OnePiece() => await EveryCardHasStats(new OnePieceSessionBuilder()
        .Player1(BonneyStarterDeckBot.Profile(), services => new BonneyStarterDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(YamatoStarterDeckBot.Profile(), services => new YamatoStarterDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session, session => [ session.Game.Board.Player1Area, session.Game.Board.Player2Area ], new OnePiecePresentation(),
        card => card.Card is OnePieceUnitCard ? 1 + (card.Attached(OnePieceAttachments.Dons).Count > 0 ? 1 : 0) : 0);

    // Its Attribute (or spell, or trap) and its property
    private static int Icons(CardBase card) => new[] { YuGiOhIcons.AttributeOf(card), YuGiOhIcons.PropertyOf(card) }.Count(icon => icon is not null);

    private static async Task EveryCardHasStats<TSession>(TSession session, System.Func<TSession, PlayAreaBase[]> areasOf, GamePresentation presentation, System.Func<CardInPlay, int> expected) where TSession : GameSession
    {
        await session.StartGame();
        var areas = areasOf(session);
        var withStats = 0;
        for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++)
        {
            await session.ExecutePhase();
            foreach(var card in areas.SelectMany(area => area.CardsInPlay))
            {
                var stats = CardStatsInPlay.StatsOf(card, presentation.FieldStats);
                Same(expected(card), stats.Count(stat => stat is not StatReading.Count), $"{card.Card.Name}'s stats [{string.Join(", ", stats)}]");
                if(stats.Count > 0) withStats++;
            }
        }
        Check(withStats > 0, "no card in play had stats");
    }
}
