using Godot;

/// <summary>A stat as a number (%Number) over whatever its scene draws behind it. The scene has the look and the size on a card.</summary>
[Tool]
public partial class StatNumberBadge : Control, IStatBadge
{
    /// <summary>The number's font size, as a ratio of the badge's height.</summary>
    [Export(PropertyHint.Range, "0.1, 1.5, 0.01")] public float NumberSize { get; set { field = value; Render(); } } = 0.75f;
    /// <summary>The outline, as a ratio of the number's font size.</summary>
    [Export(PropertyHint.Range, "0, 0.6, 0.01")] public float OutlineSize { get; set { field = value; Render(); } } = 0.2f;

    /// <summary>Editor only: the number shown there.</summary>
    [ExportGroup("Editor preview")]
    [Export(PropertyHint.Range, "1, 9")] public int SampleNumber { get; set { field = value; Render(); } } = 2;

    int shown;

    public override void _Ready()
    {
        Resized += Render;
        Render();
    }

    /// <summary>Shows <paramref name="value"/>; it has no animation of its own.</summary>
    public void Show(int value, bool animate = false)
    {
        shown = value;
        Render();
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        var number = GetNode<Label>("%Number");
        var fontSize = Mathf.Max(1, Mathf.RoundToInt(NumberSize * Size.Y));
        number.Text = (Engine.IsEditorHint() ? SampleNumber : shown).ToString();
        number.AddThemeFontSizeOverride("font_size", fontSize);
        number.AddThemeConstantOverride("outline_size", Mathf.RoundToInt(OutlineSize * fontSize));
    }
}
