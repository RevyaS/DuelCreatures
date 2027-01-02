using System.Threading.Tasks;
using ArC.CardGames;
using GdUnit4;
using Godot;

namespace ComponentTests.WeissSchwarz;

/// <summary>Weiss Schwarz's box for a card, with its power and souls.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed class WeissSchwarzCardBoxTests : CardSlotTestBase
{
    // Weiss Schwarz's power is in the middle of the box, and its souls don't cover it
    [TestCase]
    public async Task CentersThePowerAboveTheSouls()
    {
        var card = NewCards(1)[0];
        var view = await View(Zone(card), "res://Games/WeissSchwarz/Board/Zones/WeissSchwarzCardBox.tscn");
        var soul = new StatReading.Icon("res://Assets/WeissSchwarz/Triggers/soul.png") { Place = StatPlace.FooterBottomLeft, Overflow = new(0, 0.4f) };
        await view.ShowStats(card, [ new StatReading.Number(10000, 10000), soul, soul, soul ], null);
        await LaidOut();
        var stats = view.GetNode("%Stats");
        var power = stats.GetNode("%Footer").GetChild(0).GetChild<Label>(0);
        Near(view.GetGlobalRect().GetCenter().X, power.GetGlobalRect().GetCenter().X, "the middle of the power");
        var digitsBottom = power.GetGlobalRect().End.Y - power.GetThemeFont("font").GetDescent(power.GetThemeFontSize("font_size"));
        Check(digitsBottom <= stats.GetNode<Control>("%FooterBottomLeft").GetGlobalRect().Position.Y + 1, "the souls cover the power");
    }
}
