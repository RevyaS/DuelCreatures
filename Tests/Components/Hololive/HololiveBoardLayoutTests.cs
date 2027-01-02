using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Hololive;

/// <summary>
/// Hololive's board on a phone's screen: both play areas keep to their place, the corner that shows of the archive presses
/// it, as does its button in the status bar, and the bars have room for the largest counts.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class HololiveBoardLayoutTests : ComponentTestBase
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

    private Task<Control> Input() => Shown("res://Games/Hololive/Board/HololiveInputProvider.tscn");

    // Where a turned control is on the screen
    private static Rect2 OnScreen(Control control) => control.GetGlobalTransform() * new Rect2(Vector2.Zero, control.Size);

    [TestCase(Timeout = 60000)]
    [TestCategory("Shared")]
    public async Task NothingCoversAnother()
    {
        var input = await Input();
        var board = input.Descendants<HololiveBoardView>().Single();
        // As they are at their widest
        board.Descendants<PhaseLabel>().Single().Text = "Performance Phase";
        board.Descendants<BoardButtonView>().Single().Visible = true;
        board.Descendants<TurnNumberLabel>().Single().Text = "Turn 20";
        foreach(var name in new[] { "%PlayerStatus", "%OpponentStatus" }) FillWithTheMost(input.GetNode(name));
        await LaidOut();

        var nextPhase = OnScreen(board.Descendants<BoardButtonView>().Single());
        Check(nextPhase.End.X <= Screen.End.X - 16, $"Next Phase {nextPhase} touches the screen's edge");
        var row = new[] { board.GetNode<Control>("%OppHand"), board.GetNode<Control>("%Player2Area"), board.GetNode<Control>("%Player1Area"), board.GetNode<Control>("%PlayerHand"),
            input.GetNode("%PlayerStatus").GetNode<Control>("%Parts"), input.GetNode("%OpponentStatus").GetNode<Control>("%Parts"),
            board.Descendants<PhaseLabel>().Single(), board.Descendants<TurnNumberLabel>().Single(), board.Descendants<BoardButtonView>().Single() };
        foreach(var one in row)
        {
            Check(Screen.Grow(1).Encloses(OnScreen(one)), $"{one.GetPath()} {OnScreen(one)} is off the screen");
            foreach(var other in row.Where(other => other != one))
                Check(!OnScreen(one).Grow(-1).Intersects(OnScreen(other)), $"{one.GetPath()} {OnScreen(one)} covers {other.GetPath()} {OnScreen(other)}");
        }
    }

    // Tilted, each pile takes less of the screen's edge than it's tall
    [TestCase(Timeout = 60000)]
    public async Task TheArchiveStaysClearOfTheHand_AndTheDeckOfTheHoloPower()
    {
        var input = await Input();
        var board = input.Descendants<HololiveBoardView>().Single();
        var area = board.GetNode("%Player1Area");
        Rect2 Seen(string pile) => TiltedBounds(area.GetNode<Control>(pile)).Intersection(Screen);
        var hand = OnScreen(board.GetNode<Control>("%PlayerHand"));
        Check(!Seen("%Archive").Intersects(hand), $"the archive {Seen("%Archive")} reaches the hand {hand}");
        var holoPower = OnScreen(area.GetNode<Control>("%HoloPower"));
        Check(Screen.Encloses(holoPower), $"the holo power {holoPower} is partly off the screen");
        foreach(var zone in new[] { "%Collab", "%Center", "%Oshi", "%Back" })
            Check(!holoPower.Intersects(OnScreen(area.GetNode<Control>(zone))), $"the holo power {holoPower} covers {zone} {OnScreen(area.GetNode<Control>(zone))}");
        Check(Seen("%Deck").Position.Y >= Seen("%HoloPower").End.Y, $"the deck {Seen("%Deck")} reaches the holo power {Seen("%HoloPower")}");
        Apart(area.GetNode<Control>("%Deck"), area.GetNode<Control>("%Archive"), 6);
        Apart(area.GetNode<Control>("%Life"), area.GetNode<Control>("%CheerDeck"), 6);
    }

    // What shows on the screen of a tilted control, as a box
    private static Rect2 TiltedBounds(Control control)
    {
        var transform = control.GetGlobalTransform();
        var outline = new[] { Vector2.Zero, new Vector2(control.Size.X, 0), control.Size, new Vector2(0, control.Size.Y) }.Select(corner => transform * corner).ToArray();
        var screen = new[] { Vector2.Zero, new Vector2(Screen.Size.X, 0), Screen.Size, new Vector2(0, Screen.Size.Y) };
        var shown = Geometry2D.IntersectPolygons(outline, screen).SelectMany(polygon => polygon).ToList();
        return shown.Aggregate(new Rect2(shown[0], Vector2.Zero), (box, point) => box.Expand(point));
    }

    private static void FillWithTheMost(Node bar)
    {
        foreach(var (name, count) in new[] { ("Deck", 50), ("HoloPower", 20), ("Life", 6) }) bar.GetNode<CountingLabel>($"%{name}").Value = count;
        bar.GetNode<Button>("%CheerDeck").Text = "CHEER 20";
        bar.GetNode<Button>("%Archive").Text = "ARCHIVE 50";
    }

    [TestCase(Timeout = 60000)]
    public async Task TheArchivesCornerPressesIt()
    {
        var input = await Input();
        foreach(var area in new[] { "%Player1Area", "%Player2Area" })
        {
            var archive = input.Descendants<HololiveBoardView>().Single().GetNode(area).GetNode<StackZone>("%Archive");
            var pressed = 0;
            archive.Clicked += (_, _) => pressed++;
            var place = OnScreen(archive.GetParent<Control>());
            await Tap(new(area == "%Player1Area" ? place.Position.X + 30 : place.End.X - 30, place.GetCenter().Y));
            Same(1, pressed, $"presses of the archive in {area}");
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task TheBarFollowsTheGame()
    {
        Engine.TimeScale = 8;
        try
        {
            var game = await Shown("res://DebugBoardRunner/HololiveBotSession.tscn");
            var input = game.GetNode<HololiveInputProvider>("%InputProviderComponent");
            var bar = input.GetNode<HololiveStatusBar>("%PlayerStatus");
            var archive = input.Descendants<HololiveBoardView>().Single().GetNode("%Player1Area").GetNode<StackZone>("%Archive");
            var pressed = 0;
            archive.Clicked += (_, _) => pressed++;
            bar.GetNode<Button>("%Archive").EmitSignal(BaseButton.SignalName.Pressed);
            Same(1, pressed, "presses of the archive by the bar's button");

            int Seen() => SeenCheers.Colors.Sum(color => bar.GetNode<CountingLabel>($"%{color}").Value);
            for(int i = 0; i < 4000 && Seen() == 0; i++) await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
            Check(Seen() > 0, "no cheer was counted");

            bar.GetNode<Button>("%CheerDeck").EmitSignal(BaseButton.SignalName.Pressed);
            var popup = bar.GetNode<PopupPanel>("%Seen");
            Check(popup.Visible, "the cheers didn't open");
            Check(popup.Position.X >= 0 && popup.Position.X + popup.Size.X <= 1080, $"the cheers are off the screen: {popup.Position}, {popup.Size}");
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }
}
