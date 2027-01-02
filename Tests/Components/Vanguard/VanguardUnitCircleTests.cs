using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Vanguard;

/// <summary>A slot that is a unit circle: square like a box, with the circle's art.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed class VanguardUnitCircleTests : CardSlotTestBase
{
    const string UnitCircle = "res://Games/Vanguard/Board/Zones/UnitCircleZone.tscn";

    // A card lies sideways without changing the layout
    [TestCase]
    public async Task RestsWithoutGrowing() => await RestsInASquare(UnitCircle);

    // Targeted: a unit circle has its own marks, and no block
    [TestCase]
    public async Task ShowsItsOwnTargetMark()
    {
        var view = await View(Zone(), UnitCircle);
        var mark = view.GetNode<Control>("%TargetMark");
        Check(!mark.Visible, "the arrows show from the start");
        view.SetTargeted(true);
        Check(mark.Visible && !view.HasNode("TargetOver"), "the arrows don't show, or a block does");
        view.SetTargeted(false);
        Check(!mark.Visible, "the arrows stay");
    }

    // A unit circle's art shows what it's given, and its icon turns on the far side
    [TestCase]
    public async Task DrawsTheCircle()
    {
        var view = await View(Zone(), UnitCircle);
        var art = view.GetNode<UnitCircleArt>("Art");
        art.CircleColor = Colors.Red;
        art.FlippedAppearance = true;
        Same(Colors.Red, art.GetNode<TextureRect>("%CircleTexture").Modulate, "the circle's colour");
        var icon = art.GetNode<TextureRect>("%IconTexture");
        Check(icon.FlipH && icon.FlipV, "the icon isn't turned");
        Same(view.Size, art.Size, "the art's size");
    }
}
