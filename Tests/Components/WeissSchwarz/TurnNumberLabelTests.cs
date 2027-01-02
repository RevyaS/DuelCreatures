using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.WeissSchwarz;

/// <summary>Which turn it is and whose, on Weiss Schwarz's board: both players' turns are counted, the phase in the colour of whoever is playing.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed class TurnNumberLabelTests : ComponentTestBase
{
    const int MostFrames = 3000;

    [TestCase(Timeout = 60000)]
    public async Task ItCountsBothPlayersTurns_ThePhaseInTheirColours()
    {
        Engine.TimeScale = 8;
        try
        {
            Stage.Size = new(1080, 2160);
            var game = GD.Load<PackedScene>("res://DebugBoardRunner/WeissSchwarzBotSession.tscn").Instantiate<Control>();
            Stage.AddChild(game);
            var turn = game.Descendants<TurnNumberLabel>().Single();
            var phase = game.Descendants<PhaseLabel>().Single();
            Same("", turn.Text, "the turn before the first one");

            var first = await PhaseColorIn("Turn 1");
            Check(first == phase.PlayerColor || first == phase.OpponentColor, $"the phase is in neither player's colour: {first}");
            Check(await PhaseColorIn("Turn 2") != first, "the second turn is in the first player's colour");
            Same(first, await PhaseColorIn("Turn 3"), "the third turn's colour");

            async Task<Color> PhaseColorIn(string wanted)
            {
                for(int i = 0; i < MostFrames && turn.Text != wanted; i++) await Frame();
                Same(wanted, turn.Text, "the turn waited for");
                // The turn's first phase comes right after it
                var before = phase.Text;
                for(int i = 0; i < MostFrames && phase.Text == before && turn.Text == wanted; i++) await Frame();
                Same(wanted, turn.Text, "the turn once its phase shows");
                return phase.GetThemeColor("font_color");
            }

            async Task Frame() => await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }
}
