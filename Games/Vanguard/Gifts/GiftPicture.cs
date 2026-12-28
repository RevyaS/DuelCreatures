using Godot;

/// <summary>An Imaginary Gift's picture, as large as it's given: its art (%Art), or while it has none a plain card in its color with its name (%Blank, %Name).</summary>
[Tool]
public partial class GiftPicture : Control
{
    /// <summary>The name's height, as a ratio of the picture's shorter side.</summary>
    [Export(PropertyHint.Range, "0.02, 0.5, 0.01")] public float NameSize { get; set { field = value; Render(); } } = 0.17f;

    /// <summary>The gift shown; editable to see one in the editor.</summary>
    [Export] public GiftLook? Look { get; set { field = value; Render(); } }

    public override void _Ready()
    {
        Resized += Render;
        Render();
    }

    private void Render()
    {
        if(!IsNodeReady() || Look is not { } look) return;
        GetNode<TextureRect>("%Art").Texture = look.Picture;
        var blank = GetNode<ColorRect>("%Blank");
        blank.Visible = look.Picture is null;
        blank.Color = look.Color;
        var name = GetNode<Label>("%Name");
        name.Text = look.Name;
        name.AddThemeFontSizeOverride("font_size", Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(Size.X, Size.Y) * NameSize)));
    }
}
