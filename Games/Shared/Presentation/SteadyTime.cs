using System.Threading.Tasks;
using Godot;

/// <summary>
/// Time for the board's animations that a slow frame can't eat. The game works out what an answer leads to in the very
/// frame its first animation starts; by the clock, a short animation would be over by the next frame drawn. Here a frame
/// never counts for more than <see cref="LongestFrame"/>, so every animation is seen from its start.
/// </summary>
public static class SteadyTime
{
    /// <summary>The most seconds one frame moves an animation on.</summary>
    public const float LongestFrame = 1f / 20;

    /// <summary>Plays <paramref name="tween"/>, made by <paramref name="owner"/>, to its end.</summary>
    public static async Task Play(this Node owner, Tween tween)
    {
        // Moved on here instead of by the scene tree
        tween.Pause();
        var tree = owner.GetTree();
        do await owner.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        while(tween.IsValid() && tween.CustomStep(Step(owner)));
    }

    public static async Task Wait(this Node owner, float seconds)
    {
        var tree = owner.GetTree();
        for(var left = (double)seconds; left > 0; left -= Step(owner)) await owner.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    private static double Step(Node owner) => Mathf.Min(owner.GetProcessDeltaTime(), LongestFrame * Engine.TimeScale);
}
