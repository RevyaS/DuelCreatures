using Godot;

/// <summary>Rings running out from the middle of the control to its edge, thinning and fading as they go.</summary>
public partial class ShockRing : Control
{
    [Export(PropertyHint.Range, "1, 6, 1")] public int Rings { get; set; } = 2;
    /// <summary>How far each ring is behind the one before it, as a part of the way.</summary>
    [Export(PropertyHint.Range, "0, 0.5, 0.01")] public float RingGap { get; set; } = 0.16f;
    /// <summary>A ring's width as it starts, in pixels.</summary>
    [Export] public float RingWidth { get; set; } = 46;
    /// <summary>How big a ring is as it starts, against the control.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float StartRadius { get; set; } = 0.15f;

    const int Points = 64;

    /// <summary>From 0 (not started) to 1 (all gone).</summary>
    public float Progress { get; set { field = value; QueueRedraw(); } }
    public Color RingColor { get; set; } = Colors.White;

    public override void _Draw()
    {
        if(Progress is <= 0 or >= 1) return;

        float radius = Mathf.Min(Size.X, Size.Y) / 2;
        for(int ring = 0; ring < Rings; ring++)
        {
            // Every ring arrives by the end, however late it starts
            float way = (Progress - RingGap * ring) / (1 - RingGap * (Rings - 1));
            if(way is <= 0 or >= 1) continue;
            float left = 1 - way;
            DrawArc(Size / 2, radius * Mathf.Lerp(StartRadius, 1, way), 0, Mathf.Tau, Points, RingColor with { A = left }, Mathf.Max(1, RingWidth * left * left), antialiased: true);
        }
    }
}
