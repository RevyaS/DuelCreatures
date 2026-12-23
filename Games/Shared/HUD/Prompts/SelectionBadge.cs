using Godot;
using static SceneHelper;

/// <summary>
/// A badge with a short text over what it marks: which pick it was, or a count ("x3"). Hidden while it has no text. The
/// root covers the thing it marks; %Pill is the badge, placed in it by its anchors, and a wider text widens it. To draw an
/// image instead, give %Image a texture and hide %Background.
/// </summary>
public partial class SelectionBadge : Control
{
    public const string ScenePath = "res://Games/Shared/HUD/Prompts/SelectionBadge.tscn";

    Label? label;
    // Looked up when first used: the badge may be set before it's in the tree
    Label Label => label ??= GetNode<Label>("%Text");
    string? text;

    public static SelectionBadge Create() => GetScene<SelectionBadge>(ScenePath);

    public override void _Ready() => Text = text;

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

    /// <summary>Overrides the scene's font size (e.g. a card view that scales with its card).</summary>
    public void SetFontSize(int size) => Label.AddThemeFontSizeOverride("font_size", size);
}
