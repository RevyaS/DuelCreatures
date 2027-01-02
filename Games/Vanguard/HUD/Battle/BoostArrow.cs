using System;
using Godot;

/// <summary>
/// The arrow of a boost, from the booster to the unit it boosts: it comes out of the booster tip first, goes into the boosted
/// unit, and comes out again as it leaves, without a gap, until it's hidden or removed. The texture points up.
/// </summary>
public partial class BoostArrow : Node2D, ILoopingArrow
{
    [Export] public Texture2D Texture { get; set; } = null!;
    /// <summary>Seconds the tip takes from the booster to the boosted unit.</summary>
    [Export(PropertyHint.Range, "0.05,3,0.05")] public float LoopTime { get; set; } = 0.5f;
    /// <summary>The arrow's length, as a ratio of the way it goes.</summary>
    [Export(PropertyHint.Range, "0.05,1,0.05")] public float ArrowLength { get; set; } = 0.6f;

    float distance;
    // How far the tip is, from 0 to 1
    float progress;

    /// <summary>Starts going from <paramref name="from"/> to <paramref name="to"/> (in its parent's coordinates).</summary>
    public void Loop(Vector2 from, Vector2 to)
    {
        if(Texture is null) throw new InvalidOperationException($"{SceneFilePath}: set {nameof(Texture)}");
        Position = from;
        Rotation = (to - from).Angle() + Mathf.Pi / 2;
        distance = from.DistanceTo(to);
        progress = 0;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        progress = Mathf.PosMod(progress + (float)delta / LoopTime, 1f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        // The one coming out, and the one before it still going in
        DrawArrow(progress * distance);
        DrawArrow((progress + 1) * distance);
    }

    // The part of the arrow that's on the way, its tip that far along
    private void DrawArrow(float tip)
    {
        var length = ArrowLength * distance;
        var (start, end) = (Mathf.Max(tip - length, 0), Mathf.Min(tip, distance));
        if(end <= start) return;
        var image = Texture.GetSize();
        var scale = length / image.Y;
        DrawTextureRectRegion(Texture,
            new Rect2(-image.X * scale / 2, -end, image.X * scale, end - start),
            new Rect2(0, (tip - end) / scale, image.X, (end - start) / scale));
    }
}
