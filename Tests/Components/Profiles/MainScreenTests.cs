using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Profiles;

/// <summary>The main screen on a phone: every game can be reached, and the lists scroll by touch.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class MainScreenTests : ComponentTestBase
{
    static readonly Vector2 Phone = new(1080, 2160);

    private async Task<MainScreen> Open(Vector2 size)
    {
        var screen = GD.Load<PackedScene>("res://Screens/MainScreen.tscn").Instantiate<MainScreen>();
        Stage.AddChild(screen);
        screen.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        screen.Size = size;
        await LaidOut();
        return screen;
    }

    [TestCase]
    public async Task EveryGameShowsAndOpensItsTab()
    {
        var screen = await Open(Phone);
        var tabs = screen.GetNode<TabContainer>("%TabContainer");
        var buttons = screen.GetNode("%Games").GetChildren().OfType<Button>().ToList();
        Same(tabs.GetTabCount(), buttons.Count, "buttons");
        foreach(var button in buttons)
        {
            Check(screen.GetGlobalRect().Encloses(button.GetGlobalRect()), $"{button.Text} is off the screen");
            button.EmitSignal(BaseButton.SignalName.Pressed);
            await LaidOut();
            Same(button.Text, (string)tabs.GetCurrentTabControl().Name, "open tab");
            Check(screen.GetGlobalRect().Encloses(screen.GetNode<Button>("%PlayButton").GetGlobalRect()), $"Play is off the screen in {button.Text}");
        }
    }

    [TestCase]
    public async Task DraggingFromADeckScrollsWithoutPickingIt()
    {
        bool emulated = Input.EmulateTouchFromMouse;
        Input.EmulateTouchFromMouse = true;   // Lists scroll by dragging only on a touch screen
        try
        {
            var screen = await Open(new(1080, 1100));   // Too short for the lists
            var scroll = screen.GetNode<ScrollContainer>("%Scroll");
            var deck = screen.GetNode<TabContainer>("%TabContainer").GetCurrentTabControl().GetNode("%Deck").GetChildren().OfType<Button>().First();
            var from = deck.GetGlobalRect().GetCenter();

            await Drag(from, from + new Vector2(0, -200));
            Check(scroll.ScrollVertical > 0, "the list didn't scroll");
            Check(!deck.ButtonPressed, "the drag picked the deck");

            scroll.ScrollVertical = 0;
            await Seconds(0.3f);
            await Tap(deck.GetGlobalRect().GetCenter());
            Check(deck.ButtonPressed, "the tap didn't pick the deck");
        }
        finally
        {
            Input.EmulateTouchFromMouse = emulated;
        }
    }
}
