using System;
using Godot;

/// <summary>
/// A grade: its frame (%Frame, a picture per grade) with the number written over it (%Number). On the card, and on the
/// circle of a unit in play. Its scene has the font and the size on a card.
/// </summary>
[Tool]
public partial class GradeBadge : Control, IStatBadge
{
    /// <summary>The frame of each grade, from grade 0.</summary>
    [Export] public Texture2D[] Frames { get; set { field = value; Render(); } } = [];
    /// <summary>The outline of each grade's number, from grade 0.</summary>
    [Export] public Color[] OutlineColors { get; set { field = value; Render(); } } = [];
    [Export] public Color NumberColor { get; set { field = value; Render(); } } = Colors.White;
    /// <summary>The number's font size, as a ratio of the badge's height.</summary>
    [Export(PropertyHint.Range, "0.1, 1.5, 0.01")] public float NumberSize { get; set { field = value; Render(); } } = 0.75f;
    /// <summary>The outline, as a ratio of the number's font size.</summary>
    [Export(PropertyHint.Range, "0, 0.6, 0.01")] public float OutlineSize { get; set { field = value; Render(); } } = 0.2f;

    /// <summary>Editor only: the grade shown there.</summary>
    [ExportGroup("Editor preview")]
    [Export(PropertyHint.Range, "0, 4")] public int SampleGrade { get; set { field = value; Render(); } } = 3;

    int grade;

    // Looked up when used: in the editor, rebuilding the C# project resets fields while the nodes stay ready
    private TextureRect Frame => GetNode<TextureRect>($"%{nameof(Frame)}");
    private Label Number => GetNode<Label>($"%{nameof(Number)}");

    public override void _Ready()
    {
        Resized += Render;
        Render();
    }

    /// <summary>Shows <paramref name="value"/>; a grade has no animation of its own.</summary>
    public void Show(int value, bool animate = false)
    {
        grade = value;
        Render();
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        var shown = Engine.IsEditorHint() ? SampleGrade : grade;
        if(shown >= Frames.Length || shown >= OutlineColors.Length)
        {
            // In the editor the lists are filled one by one
            if(Engine.IsEditorHint()) return;
            throw new InvalidOperationException($"Grade {shown} has no frame or outline colour in {SceneFilePath}");
        }
        var fontSize = Mathf.Max(1, Mathf.RoundToInt(NumberSize * Size.Y));
        Frame.Texture = Frames[shown];
        Number.Text = shown.ToString();
        Number.AddThemeFontSizeOverride("font_size", fontSize);
        Number.AddThemeConstantOverride("outline_size", Mathf.RoundToInt(OutlineSize * fontSize));
        Number.AddThemeColorOverride("font_color", NumberColor);
        Number.AddThemeColorOverride("font_outline_color", OutlineColors[shown]);
    }
}
