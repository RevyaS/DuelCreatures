using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

/// <summary>Which turn it is, on Weiss Schwarz's board: beside the phase, on the side of whoever is playing, clear of the Next Phase button.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class TurnNumberLabelTests : ComponentTestBase
{
    const int MostFrames = 3000;

    [TestCase(Timeout = 60000)]
    public async Task ItCountsBothPlayersTurns_OnTheSideOfWhoeverPlays()
    {
        Engine.TimeScale = 8;
        try
        {
            Stage.Size = new(1080, 2160);
            var game = GD.Load<PackedScene>("res://DebugBoardRunner/WeissSchwarzBotSession.tscn").Instantiate<Control>();
            Stage.AddChild(game);
            var labels = game.Descendants<TurnNumberLabel>().ToList();
            Same(2, labels.Count, "one label for each player");
            Check(labels.All(label => label.Text == ""), "a turn shows before the first one");

            var first = await Playing("Turn 1");
            var second = await Playing("Turn 2");
            Check(first != second, "the second turn shows on the first player's side");
            Check(await Playing("Turn 3") == first, "the third turn isn't shown on the first player's side");

            var button = game.GetNode<Control>("%InputProviderComponent").Descendants<Button>().Single(next => next.Name == "NextPhase");
            foreach(var label in game.Descendants<Label>().Where(label => label is TurnNumberLabel or PhaseLabel))
                Check(!button.GetGlobalRect().Intersects(label.GetGlobalRect()), $"{label.Name} {label.GetGlobalRect()} is under Next Phase {button.GetGlobalRect()}");

            async Task<TurnNumberLabel> Playing(string turn)
            {
                for(int i = 0; i < MostFrames; i++)
                {
                    var shown = labels.Where(label => label.Visible && label.Text != "").ToList();
                    if(shown.Any(label => label.Text == turn))
                    {
                        await LaidOut();
                        return labels.Single(label => label.Visible && label.Text == turn);
                    }
                    await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
                }
                Check(false, $"waited too long for {turn}");
                return null!;
            }
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }
}
