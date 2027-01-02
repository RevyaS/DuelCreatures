using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Stats;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using Godot;

namespace ComponentTests.Vanguard;

/// <summary>
/// The power the real Vanguard board shows, in a game between bots: always the unit's own once a battle is over and
/// as an attack or phase starts, and back to what it was before the battle for a unit that was guarded.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardPowerOnBoardTests : ComponentTestBase
{
    const int MostPhases = 400;

    private sealed record Guarded(UnitCircle Circle, CardBase Card, int Before);

    [TestCase(Timeout = 60000)]
    public async Task GoesBackAfterABattle()
    {
        var animations = PresentationConfig.Animations;
        PresentationConfig.Animations = BoardSide.None;
        // Reveals are still held to be read
        Engine.TimeScale = 20;
        try
        {
            await PlayAGame();
        }
        finally
        {
            PresentationConfig.Animations = animations;
            Engine.TimeScale = 1;
        }
    }

    private async Task PlayAGame()
    {
        var session = new VanguardSessionBuilder()
            .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
            .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        await session.StartGame();
        var provider = GD.Load<PackedScene>("res://Games/Vanguard/Board/VanguardInputProvider.tscn").Instantiate<VanguardInputProvider>();
        Stage.AddChild(provider);
        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());
        var slots = provider.Board.Descendants<CardSlot>().Where(slot => slot.Space is UnitCircle).ToList();
        List<UnitCircle> Units() => slots.Select(slot => (UnitCircle)slot.Space!).Where(circle => !circle.IsEmpty).ToList();
        int? ShownPower(UnitCircle circle) => slots.Single(slot => ReferenceEquals(slot.Space, circle)).GetNode<CardStatsOverlay>("%Stats")
            .Shown.OfType<StatReading.Number>().Select(number => (int?)number.Value).FirstOrDefault();

        // The powers as the battle starts, and the guarded unit unless something else changed a power too
        Dictionary<UnitCircle, int> before = new(ReferenceEqualityComparer.Instance);
        Guarded? guarded = null;
        int compared = 0, battles = 0, wentBack = 0;
        List<string> wrong = [];

        async Task Compare(string when, CardBase? except = null)
        {
            await provider.Presenter.WhenIdle();
            foreach(var circle in Units().Where(circle => except is null || !circle.Card.IsSame(except)))
            {
                compared++;
                if(ShownPower(circle) != circle.GetOverallPower()) wrong.Add($"{when}: {circle.Card!.Name} has {circle.GetOverallPower()}, the board shows {ShownPower(circle)}");
            }
            if(guarded is { } unit && !unit.Circle.IsEmpty && unit.Circle.Card.IsSame(unit.Card))
            {
                wentBack++;
                if(ShownPower(unit.Circle) != unit.Before) wrong.Add($"{when}: {unit.Card.Name} was guarded, had {unit.Before} before, the board shows {ShownPower(unit.Circle)}");
            }
            guarded = null;
        }

        // The board must be right again before the player is asked for the next attack: by the time the game first settles
        var battleOver = false;
        session.EventBus.Subscribe<VanguardBattle>(_ => { battleOver = true; });
        session.EventBus.Settled += async () =>
        {
            if(!battleOver) return;
            battleOver = false;
            battles++;
            await Compare($"turn {session.TurnCount}, a battle over");
        };
        session.EventBus.Subscribe<AttackRequest>(async attack =>
        {
            if(battleOver) wrong.Add($"turn {session.TurnCount}: an attack starts before the board read the last battle's end");
            // The attacker is just being boosted
            await Compare($"turn {session.TurnCount}, an attack", except: attack.Attacker.Card);
            before.Clear();
            foreach(var circle in Units()) before[circle] = circle.GetOverallPower();
        });
        session.EventBus.Subscribe<GuardShieldRequest>(guard => { guarded = new(guard.Target, guard.Target.Card!, before[guard.Target]); });
        session.EventBus.Subscribe<StatChangedEvent<int>>(changed =>
        {
            if(changed.Which.IsSame(VanguardStats.Power) && changed.New > changed.Old && changed.Cause is not (GuardShieldRequest or BoostRequest)) guarded = null;
        });

        session.EventBus.Subscribe<PhaseStartedEvent>(started => Compare($"turn {session.TurnCount}, {started.Phase.GetType().Name} starts"));

        for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++) await session.ExecutePhase();
        Check(wrong.Count == 0, $"{wrong.Count} wrong of {compared}, {wentBack} guarded: {string.Join("; ", wrong.Take(8))}");
        Check(compared > 100, $"only {compared} powers were compared");
        Check(battles > 5, $"the board was read after only {battles} battles");
        Check(wentBack > 0, "no guarded unit was left to compare");
    }
}
