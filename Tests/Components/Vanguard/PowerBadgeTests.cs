using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Vanguard;

/// <summary>A unit's power in a battle counts up from 0 as it shows, and down to 0 when the unit is hit.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class PowerBadgeTests : ComponentTestBase
{
    private PowerBadge NewBadge()
    {
        var badge = GD.Load<PackedScene>("res://Games/Vanguard/HUD/Battle/PowerBadge.tscn").Instantiate<PowerBadge>();
        Stage.AddChild(badge);
        return badge;
    }

    private static string Shown(PowerBadge badge) => badge.GetNode<Label>("%Value").Text;

    [TestCase]
    public async Task CountsUpFromZeroAndDownOnAHit()
    {
        var badge = NewBadge();
        var entering = badge.Enter(9000, animate: true);
        Same("0", Shown(badge), "the power as it shows");
        await entering;
        await Seconds(0.1f);
        Same("9000", Shown(badge), "the power once counted");

        var beating = badge.Beat(animate: true);
        Same("9000", Shown(badge), "the power as the hit lands");
        await beating;
        Same("0", Shown(badge), "the power of a beaten unit");
    }

    [TestCase]
    public async Task ShowsAtOnceWithoutAnimation()
    {
        var badge = NewBadge();
        await badge.Enter(9000, animate: false);
        Same("9000", Shown(badge), "the power");
    }
}
