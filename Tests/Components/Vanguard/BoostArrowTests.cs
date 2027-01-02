using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using ArC.CardGames.Actions;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using GdUnit4;
using Godot;

namespace ComponentTests.Vanguard;

/// <summary>A boosted attack has an arrow from the booster while its arrows fly, and only then.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class BoostArrowTests : ComponentTestBase
{
    const int MostPhases = 400;

    [TestCase(Timeout = 90000)]
    public async Task ShowsWithABoostedAttackOnly()
    {
        Engine.TimeScale = 20;
        try
        {
            var session = new VanguardSessionBuilder()
                .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
                .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
                .Build().Session;
            await session.StartGame();
            var provider = GD.Load<PackedScene>("res://Games/Vanguard/Board/VanguardInputProvider.tscn").Instantiate<VanguardInputProvider>();
            Stage.AddChild(provider);
            provider.Show(session, BoardSleeves.Defaults<VanguardCard>());

            int expected = 0, shown = 0;
            var lines = provider.Board.Descendants<VanguardBattleLines>().Single();
            lines.ChildEnteredTree += child => { if(child is BoostArrow) shown++; };
            session.EventBus.Subscribe<AttackRequest>(_ => { if(session.Actions.CurrentOf<VanguardBattle>() is { Booster: not null }) expected++; });

            for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++)
            {
                await session.ExecutePhase();
                await provider.Presenter.WhenIdle();
                await Seconds(0.1f);
                Check(!lines.GetChildren().OfType<BoostArrow>().Any(), "a boost arrow stayed after its attack");
            }
            Check(expected > 0, "no attack was boosted");
            Same(expected, shown, "boost arrows");
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }
}
