using Godot;
using static SceneHelper;

/// <summary>
/// A badge with a short text over what it marks: which pick it was, or a count ("x3"). Hidden while it has no text. The
/// root covers the thing it marks; %Pill is the badge, placed in it by its anchors, and a wider text widens it. To draw an
/// image instead, give %Image a texture and hide %Background.
/// </summary>
[Tool]
public partial class SelectionBadge : Control
{
    public const string ScenePath = "res://Games/Shared/HUD/Prompts/SelectionBadge.tscn";

    /// <summary>How big the badge is, against its designed size; it grows from where it's anchored.</summary>
    [Export(PropertyHint.Range, "0.1, 5.0, 0.05, or_greater")]
    public float BadgeScale { get; set { field = value; Render(); } } = 1;

    /// <summary>The background's color, when %Background has a flat style; fully transparent keeps the scene's own.</summary>
    [Export] public Color BackgroundColor { get; set { field = value; Render(); } } = Colors.Transparent;

    /// <summary>The text's color; fully transparent keeps the scene's own.</summary>
    [Export] public Color TextColor { get; set { field = value; Render(); } } = Colors.Transparent;

    // The scene's own colors, kept once one of the settings replaced them
    StyleBox? ownBackground;
    Color? ownTextColor;

    Label? label;
    // Looked up when first used: the badge may be set before it's in the tree
    Label Label => label ??= GetNode<Label>("%Text");
    string? text;

    public static SelectionBadge Create() => GetScene<SelectionBadge>(ScenePath);

    public override void _Ready()
    {
        var pill = GetNode<Control>("%Pill");
        pill.Resized += Render;
        Render();
        // Its own scene shows it in the editor, though it has no text there
        if(!Engine.IsEditorHint()) Text = text;
        else if(text is not null) Label.Text = text;
    }

    private void Render()
    {
        if(!IsNodeReady() && !IsInsideTree()) return;
        if(GetNodeOrNull<Control>("%Pill") is not { } pill) return;
        pill.PivotOffset = pill.Size * new Vector2(pill.AnchorLeft, pill.AnchorTop);
        pill.Scale = Vector2.One * BadgeScale;

        var background = GetNode<Control>("%Background");
        if(BackgroundColor.A > 0 && background.GetThemeStylebox("panel") is StyleBoxFlat flat)
        {
            ownBackground ??= flat;
            var colored = (StyleBoxFlat)ownBackground.Duplicate();
            colored.BgColor = BackgroundColor;
            background.AddThemeStyleboxOverride("panel", colored);
        }
        else if(BackgroundColor.A == 0 && ownBackground is not null) background.AddThemeStyleboxOverride("panel", ownBackground);

        if(TextColor.A > 0)
        {
            ownTextColor ??= Label.GetThemeColor("font_color");
            Label.AddThemeColorOverride("font_color", TextColor);
        }
        else if(ownTextColor is { } own) Label.AddThemeColorOverride("font_color", own);
    }

    /// <summary>The room <see cref="FitWidth"/> leaves beside the text, for the badge's round ends, against its height.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.05, or_greater")] public float TextMargin { get; set; } = 0.25f;

    /// <summary>Scales the badge so that its text, as it is now, makes it <paramref name="width"/> wide.</summary>
    public void FitWidth(float width)
    {
        var pill = GetNode<Control>("%Pill");
        var margins = 2 * TextMargin * pill.GetCombinedMinimumSize().Y;
        pill.CustomMinimumSize = new(Label.GetCombinedMinimumSize().X + margins, pill.CustomMinimumSize.Y);
        BadgeScale = width / pill.GetCombinedMinimumSize().X;
    }

    /// <summary>The pick number shown, or null: hidden.</summary>
    public int? Number
    {
        get => int.TryParse(Text, out var number) ? number : null;
        set => Text = value?.ToString();
    }

    /// <summary>The text shown, or null: hidden.</summary>
    public string? Text
    {
        get => text;
        set
        {
            text = value;
            Visible = value is not null;
            if(IsNodeReady()) Label.Text = value ?? string.Empty;
        }
    }
}
