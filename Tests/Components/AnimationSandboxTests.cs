using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static ComponentTestBase;

/// <summary>Every animation of every game plays to its end on the sandbox, leaving no copy up and no card hidden.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class AnimationSandboxTests : ComponentTestBase
{
    [TestCase("YuGiOh", Timeout = 60000)]
    [TestCase("Vanguard", Timeout = 60000)]
    [TestCase("Hololive", Timeout = 60000)]
    [TestCase("Weiss Schwarz", Timeout = 60000)]
    public async Task PlaysEverything(string name)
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
