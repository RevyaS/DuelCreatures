using Godot;

/// <summary>Rays of light turning around the middle of the control, fading out to its edge; behind a card as it opens with an impact.</summary>
public partial class LightRays : Control
{
    [Export(PropertyHint.Range, "3, 40, 1")] public int Rays { get; set; } = 14;
    /// <summary>The part of its share of the circle a ray fills.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float RayWidth { get; set; } = 0.5f;
    /// <summary>Every other ray is this long, against the full ones.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float ShortRay { get; set; } = 0.7f;
    /// <summary>Degrees per second.</summary>
    [Export] public float TurnSpeed { get; set; } = 25;
    /// <summary>How opaque a ray is in the middle at full <see cref="Intensity"/>.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01")] public float RayAlpha { get; set; } = 0.75f;

    /// <summary>0 hides the rays; more makes them longer and brighter, 1 is full strength.</summary>
    public float Intensity { get; set; }

    /// <summary>The rays use these in turn.</summary>
    public Color[] RayColors { get; set; } = [Colors.White];

    float turned;

    public override void _Process(double delta)
    {
        if(!IsVisibleInTree()) return;
        turned += Mathf.DegToRad(TurnSpeed) * (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if(Intensity <= 0) return;

        var center = Size / 2;
        float length = Mathf.Min(Size.X, Size.Y) / 2 * Mathf.Min(Intensity, 1);
        float half = Mathf.Pi / Rays * RayWidth;
        for(int i = 0; i < Rays; i++)
        {
            float angle = turned + Mathf.Tau * i / Rays;
            float reach = length * (i % 2 == 0 ? 1 : ShortRay);
            var color = RayColors[i % RayColors.Length];
            var clear = color with { A = 0 };
            // Not a polygon: a ray still too short to have an area can't be one
            DrawPrimitive(
                [ center, center + Vector2.FromAngle(angle - half) * reach, center + Vector2.FromAngle(angle + half) * reach ],
                [ color with { A = RayAlpha * Mathf.Min(Intensity, 1) }, clear, clear ],
                []);
        }
    }
}
