using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.OnePiece;

/// <summary>
/// One Piece's board on a phone's screen: both play areas keep to their place, a full field fits in its rows, the status
/// bars have room for the largest counts, and they follow the game.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class OnePieceBoardLayoutTests : ComponentTestBase
{
    static readonly Rect2 Screen = new(0, 0, 1080, 2160);

    private async Task<Control> Shown(string scene)
    {
        Stage.Size = Screen.Size;
        var shown = GD.Load<PackedScene>(scene).Instantiate<Control>();
        Stage.AddChild(shown);
        shown.Size = Screen.Size;
        await LaidOut();
        return shown;
    }

    // Where a turned control is on the screen
    private static Rect2 OnScreen(Control control) => control.GetGlobalTransform() * new Rect2(Vector2.Zero, control.Size);

    private static void KeepApart(Control[] controls)
    {
        foreach(var one in controls)
        {
            Check(Screen.Grow(1).Encloses(OnScreen(one)), $"{one.GetPath()} {OnScreen(one)} is off the screen");
            foreach(var other in controls.Where(other => other != one))
                Check(!OnScreen(one).Grow(-1).Intersects(OnScreen(other)), $"{one.GetPath()} {OnScreen(one)} covers {other.GetPath()} {OnScreen(other)}");
        }
    }

    [TestCase(Timeout = 60000)]
    [TestCategory("Shared")]
    public async Task NothingCoversAnother()
    {
        var input = await Shown("res://Games/OnePiece/Board/OnePieceInputProvider.tscn");
        var board = input.Descendants<OnePieceBoardView>().Single();
        // As they are at their widest
        board.Descendants<PhaseLabel>().Single().Text = "Refresh Phase";
        board.Descendants<BoardButtonView>().Single().Visible = true;
        board.Descendants<TurnNumberLabel>().Single().Text = "Turn 20";
        foreach(var bar in new[] { input.GetNode("%PlayerStatus"), input.GetNode("%OpponentStatus") })
        {
            foreach(var (name, count) in new[] { ("Life", 5), ("Hand", 12), ("Deck", 50) }) bar.GetNode<CountingLabel>($"%{name}").Value = count;
            bar.GetNode<Label>("%Don").Text = "DON!! 10/10";
            bar.GetNode<Button>("%Trash").Text = "TRASH 50";
        }
        await LaidOut();

        KeepApart(
        [
            board.GetNode<Control>("%OppHand"), board.GetNode<Control>("%Player2Area"), board.GetNode<Control>("%Player1Area"), board.GetNode<Control>("%PlayerHand"),
            input.GetNode("%PlayerStatus").GetNode<Control>("%Parts"), input.GetNode("%OpponentStatus").GetNode<Control>("%Parts"),
            board.Descendants<PhaseLabel>().Single(), board.Descendants<TurnNumberLabel>().Single(), board.Descendants<BoardButtonView>().Single(),
        ]);
        foreach(var side in new[] { "%Player1Area", "%Player2Area" })
        {
            var area = board.GetNode(side);
            KeepApart([ ..new[] { "%CharacterArea", "%Leader", "%Stage", "%DonArea" }.Select(name => area.GetNode<Control>(name)) ]);
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task TheBarFollowsTheGame()
    {
        Engine.TimeScale = 8;
        try
        {
            var game = await Shown("res://DebugBoardRunner/OnePieceBotSession.tscn");
            var input = game.GetNode<OnePieceInputProvider>("%InputProviderComponent");
            var bar = input.GetNode<OnePieceStatusBar>("%PlayerStatus");
            for(int i = 0; i < 4000 && bar.GetNode<Label>("%Don").Text is "DON!! 0/0"; i++) await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
            Check(bar.GetNode<Label>("%Don").Text is not "DON!! 0/0", "no DON!! was counted");
            Check(bar.GetNode<CountingLabel>("%Life").Value > 0, "no life was counted");

            var trash = input.Board.GetNode("%Player1Area").GetNode<StackZone>("%Trash");
            var pressed = 0;
            trash.Clicked += (_, _) => pressed++;
            bar.GetNode<Button>("%Trash").EmitSignal(BaseButton.SignalName.Pressed);
            Same(1, pressed, "presses of the trash by the bar's button");
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }
}
