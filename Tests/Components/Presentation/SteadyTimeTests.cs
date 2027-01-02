using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Presentation;

/// <summary>An animation is seen from its start, however long the frame it started in takes.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class SteadyTimeTests : ComponentTestBase
{
    [TestCase]
    public async Task ASlowFrameDoesntSkipAnAnimation()
    {
        var layer = new CardFlightLayer();
        Stage.AddChild(layer);
        List<float> weights = [];
        var playing = layer.Animate(new Transition(0.3f, Easing.Linear), weights.Add);
        // The game working out what comes next
        Thread.Sleep(600);
        await playing;
        Check(weights[0] < 0.5f, $"it starts at {weights[0]}");
        Check(weights.Count > 4, $"only {weights.Count} steps were shown");
        Near(1, weights[^1], "where it ends", within: 0.001f);
    }

    [TestCase]
    public async Task ASlowFrameDoesntSkipAWait()
    {
        var frames = Engine.GetProcessFrames();
        var waiting = Stage.Wait(0.3f);
        Thread.Sleep(600);
        await waiting;
        Check(Engine.GetProcessFrames() - frames > 4, "the wait was over at once");
    }
}
