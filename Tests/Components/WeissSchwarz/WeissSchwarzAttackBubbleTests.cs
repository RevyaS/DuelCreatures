using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.WeissSchwarz;

/// <summary>The bubble of a character's attacks: it offers those it can do, and a press outside closes it.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed partial class WeissSchwarzAttackBubbleTests : CardBubbleTestBase
{
    [TestCase]
    public async Task ItOffersOnlyWhatTheGateDoes()
    {
        var gate = new Gate { Offered = [ new("Side"), new("Front") ] };
        var (_, panel) = await Open("res://Games/WeissSchwarz/HUD/WeissSchwarzAttackBubble.tscn", gate, NewCards(1)[0], new(460, 1300, 160, 220));
        var buttons = panel.Descendants<Button>().Where(button => button.IsVisibleInTree()).ToList();
        Same("Side, Front", string.Join(", ", buttons.Select(button => button.Text)), "the buttons");
        await Tap(buttons[1].GetGlobalRect().GetCenter());
        Same("Front", gate.Pressed?.Label, "the one pressed");
    }

    [TestCase]
    public async Task APressOutsideClosesIt_AndSaysWhere()
    {
        var gate = new Gate { Offered = [ new("Direct") ] };
        var (bubble, _) = await Open("res://Games/WeissSchwarz/HUD/WeissSchwarzAttackBubble.tscn", gate, NewCards(1)[0], new(460, 1300, 160, 220));
        Vector2? pressed = null;
        bubble.PressedOutside += (at, _) => pressed = at;
        await Tap(new(540, 1400));
        Check(!bubble.Visible, "it stays open");
        Same(new Vector2(540, 1400), pressed, "where it was pressed");
        Check(gate.Pressed is null, "a press outside did something");
    }
}
