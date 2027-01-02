using System.Threading.Tasks;
using GdUnit4;

namespace ComponentTests.Hud;

/// <summary>A number that counts to its new value.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class CountingLabelTests : ComponentTestBase
{
    private CountingLabel NewLabel(float countTime)
    {
        var label = new CountingLabel { Format = "LP {0}", CountTime = countTime, Value = 8000 };
        Stage.AddChild(label);
        return label;
    }

    [TestCase]
    public async Task CountsToTheNewValue()
    {
        var label = NewLabel(0.3f);
        Same("LP 8000", label.Text, "the first number");
        label.CountTo(6000);
        Same("LP 8000", label.Text, "the number as it starts counting");
        await Seconds(0.6f);
        Same("LP 6000", label.Text, "the number once counted");
    }

    // A second change before the first is counted ends on the second
    [TestCase]
    public async Task EndsOnTheLastValue()
    {
        var label = NewLabel(0.3f);
        label.CountTo(6000);
        label.CountTo(7000);
        await Seconds(0.6f);
        Same("LP 7000", label.Text, "the number after two changes");
    }

    [TestCase]
    public void ShowsAtOnceWithoutCountTime()
    {
        var label = NewLabel(0);
        label.CountTo(100);
        Same("LP 100", label.Text, "the number");
    }
}
