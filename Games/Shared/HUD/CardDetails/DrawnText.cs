using Godot;

/// <summary>How a texture that draws itself (NumberBadge, TextBanner) writes: sizes are ratios of the height it's drawn at.</summary>
[Tool]
[GlobalClass]
public partial class DrawnText : Resource
{
    /// <summary>The font; the project's own when not set.</summary>
    [Export] public Font? Font { get; set { field = value; EmitChanged(); } }
    [Export] public Color Color { get; set { field = value; EmitChanged(); } } = Colors.White;
    [Export] public float Size { get; set { field = value; EmitChanged(); } } = 0.6f;
    /// <summary>How much bolder than the font the text is, as a ratio of the font size.</summary>
    [Export] public float Boldness { get; set { field = value; EmitChanged(); } } = 0.07f;
    /// <summary>How high the font's capitals and digits are, as a ratio of its size: what the text is centred by.</summary>
    [Export] public float CapHeight { get; set { field = value; EmitChanged(); } } = 0.71f;

    Font Used => Font ?? ThemeDB.FallbackFont;

    /// <summary>How wide <paramref name="text"/> is, drawn at <paramref name="height"/>.</summary>
    public float WidthOf(string text, float height) => Used.GetStringSize(text, fontSize: FontSize(height)).X;

    /// <summary>Writes <paramref name="text"/> on <paramref name="canvas"/>, its middle at <paramref name="center"/>.</summary>
    public void Draw(Rid canvas, string text, Vector2 center, float height, Color modulate)
    {
        var size = FontSize(height);
        var start = center + new Vector2(-WidthOf(text, height), size * CapHeight) / 2;
        Used.DrawStringOutline(canvas, start, text, fontSize: size, size: Mathf.RoundToInt(size * Boldness), modulate: Color * modulate);
        Used.DrawString(canvas, start, text, fontSize: size, modulate: Color * modulate);
    }

    private int FontSize(float height) => Mathf.Max(1, Mathf.RoundToInt(height * Size));
}
