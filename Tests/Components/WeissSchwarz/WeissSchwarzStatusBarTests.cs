using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.WeissSchwarz;

/// <summary>Weiss Schwarz's status bars: clear of the board and the card details, with room for the largest counts, and current with the game.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class WeissSchwarzStatusBarTests : ComponentTestBase
{
    static readonly Rect2 Screen = new(0, 0, 1080, 2160);
    static readonly string[] Bars = [ "%PlayerStatus", "%OpponentStatus" ];

    private async Task<Control> Shown(string scene)
    {
        Stage.Size = Screen.Size;
        var shown = GD.Load<PackedScene>(scene).Instantiate<Control>();
        Stage.AddChild(shown);
        shown.Size = Screen.Size;
        await LaidOut();
        return shown;
    }

    [TestCase(Timeout = 60000)]
    public async Task TheBarsCoverNothing()
    {
        var input = await Shown("res://Games/WeissSchwarz/Board/WeissSchwarzInputProvider.tscn");
        var overlay = input.GetNode<Control>("%CardDetails");
        Check(!overlay.Visible, "the sample card's details show before any card was tapped");
        overlay.Show();
        foreach(var name in Bars)
        {
            var bar = input.GetNode(name);
            foreach(var (count, most) in new[] { ("Deck", 50), ("Stock", 50), ("Clock", 10), ("Level", 4) }) bar.GetNode<CountingLabel>($"%{count}").Value = most;
        }
        await LaidOut();
        var details = input.Descendants<WeissSchwarzCardDetails>().Single(part => part.IsVisibleInTree()).GetGlobalRect();
        var board = input.Descendants<WeissSchwarzBoardView>().Single();
        var hands = new[] { "%OppHand", "%PlayerHand" }.Select(hand => board.GetNode<Control>(hand).GetGlobalRect()).ToList();
        Check(!hands[0].Grow(-1).Intersects(details), $"the details {details} cover the opponent's hand {hands[0]}");
        foreach(var name in Bars)
        {
            var parts = input.GetNode(name).GetNode<Control>("%Parts").GetGlobalRect();
            Check(Screen.Encloses(parts), $"{name} {parts} is off the screen");
            Check(!parts.Intersects(details), $"{name} {parts} covers the details {details}");
            foreach(var hand in hands) Check(!parts.Intersects(hand), $"{name} {parts} covers a hand {hand}");
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task TheyFollowTheGame()
    {
        Engine.TimeScale = 8;
        try
        {
            var game = await Shown("res://DebugBoardRunner/WeissSchwarzBotSession.tscn");
            var input = game.GetNode<WeissSchwarzInputProvider>("%InputProviderComponent");
            int Count(string bar, string name) => input.GetNode(bar).GetNode<CountingLabel>($"%{name}").Value;
            for(int i = 0; i < 6000 && !Bars.Any(bar => Count(bar, "Level") > 0); i++) await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
            var leveled = Bars.FirstOrDefault(bar => Count(bar, "Level") > 0);
            Check(leveled is not null, "nobody leveled up");
            Same(Count(leveled!, "Level"), input.GetNode(leveled!).GetNode<DangerGauge>("%LevelGauge").Value, "the gauge");
            foreach(var bar in Bars) Check(Count(bar, "Deck") is > 0 and < 50, $"{bar}'s deck is {Count(bar, "Deck")}");
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }
}
