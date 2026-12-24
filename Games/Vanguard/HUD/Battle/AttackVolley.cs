using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// An attack flying at its target: its arrows (its Sprite2D children, pointing right, the front one first, placed as the
/// arrow they start as) leave together and come apart, each slower than the one before. Laid out in AttackVolley.tscn.
/// </summary>
public partial class AttackVolley : Node2D
{
    /// <summary>Seconds each arrow takes to reach the target, from the front one.</summary>
    [Export] public float[] FlightTimes { get; set; } = [ 0.35f, 0.5f, 0.68f ];
    /// <summary>The arrows' size.</summary>
    [Export] public float ArrowScale { get; set; } = 0.55f;
    [Export] public Tween.TransitionType Transition { get; set; } = Tween.TransitionType.Quad;
    [Export] public Tween.EaseType Ease { get; set; } = Tween.EaseType.In;
    /// <summary>Seconds an arrow takes to fade once it's there.</summary>
    [Export] public float FadeTime { get; set; } = 0.1f;

    /// <summary>Flies from <paramref name="from"/> to <paramref name="to"/> (in its parent's coordinates), until the last arrow is there.</summary>
    public async Task Fly(Vector2 from, Vector2 to)
    {
        var arrows = GetChildren().OfType<Sprite2D>().ToList();
        if(arrows.Count == 0 || arrows.Count != FlightTimes.Length) throw new InvalidOperationException($"{SceneFilePath} has {arrows.Count} arrows and {FlightTimes.Length} {nameof(FlightTimes)}");
        Position = from;
        Rotation = (to - from).Angle();
        Scale = Vector2.One * ArrowScale;
        var there = new Vector2(from.DistanceTo(to) / ArrowScale, 0);
        foreach(var (arrow, time) in arrows.Zip(FlightTimes))
        {
            var tween = CreateTween();
            tween.TweenProperty(arrow, "position", there, time).SetTrans(Transition).SetEase(Ease);
            tween.TweenProperty(arrow, "modulate:a", 0f, FadeTime);
        }
        await ToSignal(GetTree().CreateTimer(FlightTimes.Max() + FadeTime), SceneTreeTimer.SignalName.Timeout);
    }
}
