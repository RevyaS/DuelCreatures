using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

/// <summary>The board keeps below the phone's camera, in every game, and still reaches the bottom of the screen.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class CameraInsetTests : ComponentTestBase
{
    // A 19.5:9 phone, the camera covering the top
    static readonly Vector2 Screen = new(1080, 2340);
    const float Camera = 110;

    [TestCase("res://Games/Vanguard/Board/VanguardInputProvider.tscn", Timeout = 60000)]
    [TestCase("res://Games/YuGiOh/Board/YuGiOhInputProvider.tscn", Timeout = 60000)]
    [TestCase("res://Games/Hololive/Board/HololiveInputProvider.tscn", Timeout = 60000)]
    [TestCase("res://Games/WeissSchwarz/Board/WeissSchwarzInputProvider.tscn", Timeout = 60000)]
    [TestCase("res://Games/OnePiece/Board/OnePieceInputProvider.tscn", Timeout = 60000)]
    public async Task TheBoardStartsBelowTheCamera(string scene)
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
}
