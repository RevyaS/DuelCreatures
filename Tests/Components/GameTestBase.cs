using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// What every game does with the shared code: its cards in play have stats, its attacks are drawn, its board keeps below the
/// camera, and its animations play. Each game has a class of these, so a change in one game runs only its own.
/// </summary>
public abstract class GameTestBase : ComponentTestBase
{
    const int MostStatPhases = 60;
    const int MostBattlePhases = 400;

    // A 19.5:9 phone, the camera covering the top
    static readonly Vector2 Screen = new(1080, 2340);
    const float Camera = 110;

    /// <summary>In a game between bots, every card in play has as many stats as <paramref name="expected"/> says its game's slots show.</summary>
    protected static async Task EveryCardHasStats<TSession>(TSession session, Func<TSession, PlayAreaBase[]> areasOf, GamePresentation presentation, Func<CardInPlay, int> expected) where TSession : GameSession
    {
        await session.StartGame();
        var areas = areasOf(session);
        var withStats = 0;
        for(int phase = 0; phase < MostStatPhases && !session.IsGameOver(); phase++)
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

    /// <summary>In a game between bots, every attack is announced inside its battle, with zones to draw it between, and its battle's end is announced too.</summary>
    protected static async Task EveryAttackIsDrawn(GameSession session)
    {
        await session.StartGame();
        int attacks = 0, drawn = 0, ended = 0;
        session.EventBus.Subscribe<AttackRequest>(attack =>
        {
            attacks++;
            if(session.Actions.CurrentOf<Battle>() is { } battle && BattleLines.ZonesOf(session, battle, attack.Targets) is not null) drawn++;
        });
        session.EventBus.Subscribe<Battle>(_ => { ended++; });
        for(int phase = 0; phase < MostBattlePhases && !session.IsGameOver(); phase++)
            await session.ExecutePhase();
        Check(attacks > 0, "the bots attacked");
        Same(attacks, drawn, "attacks with zones to draw them between");
        // The last battle may end the game before it's over
        Check(ended >= attacks - 1, $"{ended} of {attacks} battles were announced as over");
    }

    /// <summary>The board of the input provider <paramref name="scene"/> keeps below the phone's camera, and still reaches the bottom of the screen.</summary>
    protected async Task StartsBelowTheCamera(string scene)
    {
        Stage.Size = Screen;
        var input = GD.Load<PackedScene>(scene).Instantiate<Control>();
        Stage.AddChild(input);
        input.Size = Screen;
        input.Descendants<CameraInset>().Single().DesktopInset = Camera;
        await LaidOut();

        Control Bar(string name) => input.Descendants<Control>().Single(control => control.Name == name);
        Near(Camera, Bar("OpponentStatus").GetGlobalRect().Position.Y, "top of the opponent's status bar");
        Near(Screen.Y, Bar("PlayerStatus").GetGlobalRect().End.Y, "bottom of the player's status bar");
    }

    /// <summary>Every animation of the game called <paramref name="name"/> plays to its end on the sandbox, leaving no copy up and no card hidden.</summary>
    protected async Task PlaysEverything(string name)
    {
        var sandbox = GD.Load<PackedScene>("res://DebugBoardRunner/AnimationSandbox.tscn").Instantiate<AnimationSandbox>();
        Stage.AddChild(sandbox);
        sandbox.Size = new(1080, 2160);
        await LaidOut();
        var stage = sandbox.GetNode<AnimationStage>("%Stage");
        var game = SandboxGames.All.Single(each => each.Name == name);
        Engine.TimeScale = 8;
        try
        {
            foreach(var sample in game.Samples().Where(sample => sample.Group != "Sounds"))
            {
                var error = await sandbox.Play(game, sample);
                Check(error is null, $"{sample.Name} failed: {error}");
                await LaidOut();
                Same(0, stage.Flights.GetChildCount(), $"copies left up by {sample.Name}");
                foreach(var zone in System.Enum.GetValues<StageZone>())
                {
                    var hidden = stage.View(zone).Displayed.Cards.Any(shown => stage.View(zone).FindCardNode(shown.Card)!.Modulate.A < 1);
                    Check(!hidden, $"{sample.Name} left a card hidden in {zone}");
                }
            }
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }
}
