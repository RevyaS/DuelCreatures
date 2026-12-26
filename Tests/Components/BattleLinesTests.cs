using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using ArC.CardGames.OnePiece;
using ArC.CardGames.OnePiece.Bots;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.WeissSchwarz.Bots;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;
using GdUnit4;
using static ComponentTestBase;

/// <summary>In a game between bots, every attack is announced inside its battle, with zones to draw it between, and its battle's end is announced too.</summary>
[TestSuite]
public sealed class BattleLinesTests
{
    const int MostPhases = 400;

    [TestCase(Timeout = 120000)]
    public async Task Vanguard() => await EveryAttackIsDrawn(new VanguardSessionBuilder()
        .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session);

    [TestCase(Timeout = 120000)]
    public async Task YuGiOh() => await EveryAttackIsDrawn(new YuGiOhSessionBuilder()
        .Player1(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services => new ExosisterTacticalTryDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services => new ExosisterTacticalTryDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session);

    [TestCase(Timeout = 120000)]
    public async Task Hololive() => await EveryAttackIsDrawn(new HololiveSessionBuilder()
        .Player1(TokinoSoraDeckBot.Profile(), services => new TokinoSoraDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(AZKiDeckBot.Profile(), services => new AZKiDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session);

    [TestCase(Timeout = 120000)]
    public async Task WeissSchwarz() => await EveryAttackIsDrawn(new WeissSchwarzSessionBuilder()
        .Player1(new(NikkeTrialDeckBot.NikkeTrialDeck), services => new NikkeTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(new(NikkeTrialDeckBot.NikkeTrialDeck), services => new NikkeTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session);

    [TestCase(Timeout = 120000)]
    public async Task OnePiece() => await EveryAttackIsDrawn(new OnePieceSessionBuilder()
        .Player1(BonneyStarterDeckBot.Profile(), services => new BonneyStarterDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(YamatoStarterDeckBot.Profile(), services => new YamatoStarterDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .Build().Session);

    private static async Task EveryAttackIsDrawn(GameSession session)
    {
        await session.StartGame();
        int attacks = 0, drawn = 0, ended = 0;
        session.EventBus.Subscribe<AttackRequest>(attack =>
        {
            attacks++;
            if(session.Actions.CurrentOf<Battle>() is { } battle && BattleLines.ZonesOf(session, battle, attack.Targets) is not null) drawn++;
        });
        session.EventBus.Subscribe<Battle>(_ => { ended++; });
        for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++)
            await session.ExecutePhase();
        Check(attacks > 0, "the bots attacked");
        Same(attacks, drawn, "attacks with zones to draw them between");
        // The last battle may end the game before it's over
        Check(ended >= attacks - 1, $"{ended} of {attacks} battles were announced as over");
    }
}
