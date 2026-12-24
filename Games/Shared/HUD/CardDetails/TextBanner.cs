using System;
using Godot;

/// <summary>
/// A text on a background as long as the text needs, as a texture: it draws itself, so it goes wherever an image does (e.g.
/// in the middle of a skill text). Only the background's middle stretches: its ends (<see cref="LeftEnd"/>, <see cref="RightEnd"/>)
/// keep their shape. The text is translated (Godot's translations). Sizes are ratios of the height it's drawn at.
/// </summary>
[Tool]
[GlobalClass]
public partial class TextBanner : Texture2D
{
    // Only its proportions count: whoever draws it says how big
    const int Height = 128;

    [Export] public string Text { get; set { field = value; EmitChanged(); } } = "";
    [Export] public Texture2D? Background { get; set { field = value; EmitChanged(); } }
    [Export] public DrawnText? Writing { get; set { field = value; EmitChanged(); } }
    /// <summary>How much of the background's left and right doesn't stretch.</summary>
    [Export] public float LeftEnd { get; set { field = value; EmitChanged(); } } = 0.25f;
    [Export] public float RightEnd { get; set { field = value; EmitChanged(); } } = 0.25f;
    /// <summary>The room left of the text and right of it.</summary>
    [Export] public float LeftMargin { get; set { field = value; EmitChanged(); } } = 0.22f;
    [Export] public float RightMargin { get; set { field = value; EmitChanged(); } } = 0.22f;

    string Shown => Tr(Text);

    public override int _GetHeight() => Height;
    public override bool _HasAlpha() => true;

    // Never shorter than its two ends
    public override int _GetWidth() => Mathf.CeilToInt(Mathf.Max(
        (LeftMargin + RightMargin) * Height + (Writing?.WidthOf(Shown, Height) ?? 0),
        (LeftEnd + RightEnd) * Height));

    public override void _Draw(Rid toCanvasItem, Vector2 pos, Color modulate, bool transpose)
        => DrawBanner(toCanvasItem, new(pos, GetSize()), modulate);

    public override void _DrawRect(Rid toCanvasItem, Rect2 rect, bool tile, Color modulate, bool transpose)
        => DrawBanner(toCanvasItem, rect, modulate);

    public override void _DrawRectRegion(Rid toCanvasItem, Rect2 rect, Rect2 srcRect, Color modulate, bool transpose, bool clipUV)
        => DrawBanner(toCanvasItem, rect, modulate);

    private void DrawBanner(Rid canvas, Rect2 rect, Color modulate)
    {
        if(Background is null || Writing is null)
        {
            // Being set up in the inspector
            if(Engine.IsEditorHint()) return;
            throw new InvalidOperationException($"The banner \"{Text}\" needs a {nameof(Background)} and a {nameof(Writing)}");
        }
        var (height, source) = (rect.Size.Y, Background.GetSize());
        Slice(0, LeftEnd * height, 0, LeftEnd * source.Y);
        Slice(LeftEnd * height, rect.Size.X - RightEnd * height, LeftEnd * source.Y, source.X - RightEnd * source.Y);
        Slice(rect.Size.X - RightEnd * height, rect.Size.X, source.X - RightEnd * source.Y, source.X);

        var middle = (LeftMargin * height + rect.Size.X - RightMargin * height) / 2;
        Writing.Draw(canvas, Shown, rect.Position + new Vector2(middle, height / 2), height, modulate);

        void Slice(float from, float to, float sourceFrom, float sourceTo) => Background.DrawRectRegion(canvas,
            new(rect.Position.X + from, rect.Position.Y, to - from, height), new(sourceFrom, 0, sourceTo - sourceFrom, source.Y), modulate);
    }
}
