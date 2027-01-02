using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Hud;

/// <summary>The phase being played, in the turn player's colour: the next one takes its place.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class PhaseBannerTests : ComponentTestBase
{
    [TestCase]
    public async Task TheNextPhaseTakesItsPlace()
    {
        var banner = new PhaseBanner { SlideInTime = 0.05f, ReadTime = 0.1f, SlideOutTime = 0.05f, Size = new(600, 100) };
        Stage.AddChild(banner);
        Check(!banner.Visible, "it shows before a phase starts");
        var rest = banner.Position.X;

        foreach(var (phase, text, opponent) in new[] { ("Main Phase", "MAIN PHASE", true), ("Stand Phase", "STAND PHASE", false) })
        {
            await banner.Play(phase, opponent);
            Check(banner.Visible, $"{phase} isn't shown while it's played");
            Same(text, banner.Text, "the phase");
            Same(opponent ? banner.OpponentGlow : banner.PlayerGlow, banner.GetThemeColor("font_outline_color"), $"{phase}'s glow");
            Near(rest, banner.Position.X, $"where {phase} ends");
            Same(Colors.White, banner.Modulate, $"{phase} faded in");
        }
    }
}
