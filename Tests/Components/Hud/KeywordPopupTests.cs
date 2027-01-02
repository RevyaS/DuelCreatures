using System.Threading.Tasks;
using ArC.CardGames.Skills;
using GdUnit4;
using Godot;

namespace ComponentTests.Hud;

/// <summary>The window a tapped keyword opens: as high as its text needs, from the first opening on.</summary>
[TestSuite]
[RequireGodotRuntime]
public class KeywordPopupTests : ComponentTestBase
{
    static readonly Vector2 Tapped = new(400, 600);
    static readonly Keyword Boost = new("Boost", "When another unit in the same column attacks, you may rest this unit: the attacking unit gets this unit's power until the end of that battle.");

    [TestCase]
    public async Task TheFirstOpening_IsAsHighAsTheNextOnes()
    {
        var popup = GD.Load<PackedScene>("res://Games/Shared/HUD/CardDetails/KeywordPopup.tscn").Instantiate<KeywordPopup>();
        Stage.AddChild(popup);
        await LaidOut();

        popup.ShowKeyword(Boost, Tapped);
        await LaidOut();
        var first = new Rect2I(popup.Position, popup.Size);
        popup.Hide();
        await LaidOut();
        popup.ShowKeyword(Boost, Tapped);
        await LaidOut();

        Same(new Rect2I(popup.Position, popup.Size), first, "where the first opening is");
    }
}
