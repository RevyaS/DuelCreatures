using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using static ComponentTestBase;

namespace ComponentTests.Vanguard;

/// <summary>In a game between bots, a unit's power as read for the board is never left behind: what a battle added (a boost, a guard) goes with it.</summary>
[TestSuite]
public sealed class UnitPowerTests
{
    const int MostPhases = 400;

    [TestCase(Timeout = 60000)]
    public async Task PowerIsReadAgainAfterABattle()
    {
        var session = new VanguardSessionBuilder()
            .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
            .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        await session.StartGame();

        Dictionary<UnitCircle, int?> read = new(ReferenceEqualityComparer.Instance);
        HashSet<UnitCircle> attacked = new(ReferenceEqualityComparer.Instance);
        List<SettledReading> readings = [];
        session.EventBus.Subscribe<AttackRequest>(_ =>
        {
            foreach(var circle in session.Actions.CurrentOf<VanguardBattle>()!.TargetSpaces.Where(attacked.Add))
            {
                readings.Add(SettledReading.Of(session.EventBus, null, () => PowerOf(circle), power => { read[circle] = power; }));
            }
        });
        var raised = 0;
        session.EventBus.Subscribe<GuardShieldRequest>(_ => { raised++; });

        for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++)
        {
            var turn = session.TurnCount;
            await session.ExecutePhase();
            if(session.IsGameOver()) break;
            // What lasts until the end of the turn is read again as the next one starts
            if(session.TurnCount != turn) continue;
            foreach(var (circle, power) in read) Same(PowerOf(circle), power, $"the power read after phase {phase + 1}");
        }
        Check(attacked.Count > 0, "nothing was attacked");
        Check(raised > 0, "nobody guarded");
        foreach(var reading in readings) reading.Dispose();
    }

    private static int? PowerOf(UnitCircle circle) => circle.IsEmpty ? null : circle.GetOverallPower();
}
