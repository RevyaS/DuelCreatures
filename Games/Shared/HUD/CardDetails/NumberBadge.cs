using System;
using System.Globalization;
using Godot;

/// <summary>
/// A number in a circle, as a texture: it draws itself, so any number goes wherever an image does (e.g. in the middle of a
/// skill text, where a RichTextLabel takes no controls). Set its look once, then ask for each number (<see cref="Showing"/>).
/// Its sizes are ratios of the height it's drawn at.
/// </summary>
[Tool]
[GlobalClass]
public partial class NumberBadge : Texture2D
{
    // Only its proportions count: whoever draws it says how big
    const int Side = 128;

    [Export] public int Number { get; set { field = value; EmitChanged(); } } = 1;
    [Export] public Color FillColor { get; set { field = value; EmitChanged(); } } = new(0.1f, 0.16f, 0.47f);
    [Export] public Color RingColor { get; set { field = value; EmitChanged(); } } = Colors.White;
    /// <summary>The circle across, ring included.</summary>
    [Export] public float CircleSize { get; set { field = value; EmitChanged(); } } = 0.9f;
    [Export] public float RingWidth { get; set { field = value; EmitChanged(); } } = 0.05f;
    /// <summary>How one digit is written, and a number of more, which has to be narrower.</summary>
    [Export] public DrawnText? Digit { get; set { field = value; EmitChanged(); } }
    [Export] public DrawnText? LongNumber { get; set { field = value; EmitChanged(); } }

    /// <summary>This badge with <paramref name="number"/> in it.</summary>
    public NumberBadge Showing(int number)
    {
        var badge = (NumberBadge)Duplicate();
        badge.Number = number;
        return badge;
    }

    public override int _GetWidth() => Side;
    public override int _GetHeight() => Side;
    public override bool _HasAlpha() => true;

    public override void _Draw(Rid toCanvasItem, Vector2 pos, Color modulate, bool transpose)
        => DrawBadge(toCanvasItem, new(pos, new(Side, Side)), modulate);

    public override void _DrawRect(Rid toCanvasItem, Rect2 rect, bool tile, Color modulate, bool transpose)
        => DrawBadge(toCanvasItem, rect, modulate);

    public override void _DrawRectRegion(Rid toCanvasItem, Rect2 rect, Rect2 srcRect, Color modulate, bool transpose, bool clipUV)
        => DrawBadge(toCanvasItem, rect, modulate);

    private void DrawBadge(Rid canvas, Rect2 rect, Color modulate)
    {
        var text = Number.ToString(CultureInfo.InvariantCulture);
        if((text.Length > 1 ? LongNumber : Digit) is not { } writing)
        {
            // Being set up in the inspector
            if(Engine.IsEditorHint()) return;
            throw new InvalidOperationException($"The badge of {Number} needs a {nameof(Digit)} and a {nameof(LongNumber)}");
        }
        var (side, center) = (Mathf.Min(rect.Size.X, rect.Size.Y), rect.GetCenter());
        var radius = side * CircleSize / 2;
        RenderingServer.CanvasItemAddCircle(canvas, center, radius, RingColor * modulate, antialiased: true);
        RenderingServer.CanvasItemAddCircle(canvas, center, radius - side * RingWidth, FillColor * modulate, antialiased: true);
        writing.Draw(canvas, text, center, side, modulate);
    }
}
