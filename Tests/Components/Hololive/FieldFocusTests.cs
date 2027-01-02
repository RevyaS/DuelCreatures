using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Hololive;

/// <summary>
/// The board enlarged into a screen's %FieldFocus, on Hololive's field selection screen, whose scene changes the fit: a
/// change of it fits the board again, and it's put back while the prompt layer is collapsed.
/// </summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed class FieldFocusTests : ComponentTestBase
{
    static readonly Vector2 ScreenSize = new(1080, 2160);
    static readonly Vector2 BoardSize = new(400, 200);

    [TestCase]
    public async Task TheBoardFollowsTheFit()
    {
        var provider = GD.Load<PackedScene>("res://Games/Hololive/Board/HololiveInputProvider.tscn").Instantiate<Control>();
        Stage.Size = ScreenSize;
        Stage.AddChild(provider);
        var screen = provider.GetNode<FieldSelectView>("%FieldSelect");
        var focus = screen.GetNode<FieldFocus>("%FieldFocus");
        Check(focus is { Zoom: 1.35f, FixedZoomCenter: true, MarginTop: 25 }, $"Hololive's fit is lost: zoom {focus.Zoom}, top margin {focus.MarginTop}");

        var board = new Control { Size = BoardSize };
        Stage.AddChild(board);
        var enlarged = new EnlargedField(screen, focus);
        enlarged.Show(board, [ board ]);
        screen.Show();
        await LaidOut();
        CheckFit("shown");

        focus.Zoom = 1;
        focus.MarginSides = 40;
        await LaidOut();
        CheckFit("with another zoom and margin");
        var center = board.GetGlobalRect().GetCenter();
        Near(focus.GetGlobalRect().GetCenter().X, center.X, "the board's middle");

        var layer = screen.Layer!;
        layer.Collapse();
        Same(Vector2.One, board.Scale, "the board's scale while collapsed");
        layer.Expand();
        for(int i = 0; i < 300 && !focus.IsFocused; i++) await LaidOut();
        await LaidOut();
        CheckFit("expanded again");

        enlarged.Clear();
        Same(Vector2.One, board.Scale, "the board's scale once cleared");

        void CheckFit(string when)
        {
            var room = focus.Size - new Vector2(2 * focus.MarginSides, focus.MarginTop + focus.MarginBottom);
            Near(Mathf.Min(room.X / BoardSize.X, room.Y / BoardSize.Y) * focus.Zoom, board.Scale.X, $"the board's scale, {when}", within: 0.01f);
        }
    }
}
