using Godot;

/// <summary>
/// A few chevrons drawn one above the other ("v v", or "^ ^"), e.g. the handle of a collapsed prompt layer. Drawn, so it
/// needs no font with the glyph. Colour, size and direction are exported.
/// </summary>
[Tool]
[GlobalClass]
public partial class ChevronIndicator : Control
{
    [Export(PropertyHint.Range, "1, 5, 1")]
    public int Count { get; set { field = value; QueueRedraw(); } } = 2;

    [Export]
    public bool PointsDown { get; set { field = value; QueueRedraw(); } } = true;

    [Export]
    public Color Color { get; set { field = value; QueueRedraw(); } } = new(1f, 1f, 1f, 0.85f);

    [Export]
    public float Thickness { get; set { field = value; QueueRedraw(); } } = 6;

    /// <summary>Width and height of one chevron.</summary>
    [Export]
    public Vector2 ChevronSize { get; set { field = value; UpdateMinimumSize(); QueueRedraw(); } } = new(60, 18);

    [Export]
    public float Spacing { get; set { field = value; UpdateMinimumSize(); QueueRedraw(); } } = 6;

    public override Vector2 _GetMinimumSize() => new(ChevronSize.X, Count * ChevronSize.Y + (Count - 1) * Spacing);

    public override void _Draw()
    {
        var total = _GetMinimumSize();
        var origin = (Size - total) / 2;
        for(int i = 0; i < Count; i++)
        {
            var top = origin.Y + i * (ChevronSize.Y + Spacing);
            float tipY = PointsDown ? top + ChevronSize.Y : top;
            float endsY = PointsDown ? top : top + ChevronSize.Y;
            DrawPolyline([
                new(origin.X, endsY),
                new(origin.X + ChevronSize.X / 2, tipY),
                new(origin.X + ChevronSize.X, endsY),
            ], Color, Thickness, antialiased: true);
        }
    }
}
