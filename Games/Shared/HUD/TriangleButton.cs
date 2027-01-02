using Godot;

/// <summary>
/// A button with a plain triangle on it, pointing left or right (e.g. to the next card). All of its area is pressed, however
/// small the triangle; disabled it shows nothing. Drawn, so it needs no picture and no font with the glyph.
/// </summary>
[Tool]
[GlobalClass]
public partial class TriangleButton : Button
{
    [Export] public bool PointsLeft { get; set { field = value; QueueRedraw(); } }
    [Export] public Color TriangleColor { get; set { field = value; QueueRedraw(); } } = Colors.White;
    [Export] public Vector2 TriangleSize { get; set { field = value; QueueRedraw(); } } = new(44, 76);

    public override void _Draw()
    {
        if(Disabled) return;
        var back = TriangleSize.X / (PointsLeft ? 2 : -2);
        var center = Size / 2;
        DrawColoredPolygon([ center - new Vector2(back, 0), center + new Vector2(back, -TriangleSize.Y / 2), center + new Vector2(back, TriangleSize.Y / 2) ], TriangleColor);
    }
}
