using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// The box over the target of an aim that offers choices (InputScope.Aim with choices, e.g. Weiss Schwarz's "Side" |
/// "Front"): the target splits into regions stacked top to bottom, the region under the pointer is tinted, and letting
/// go there picks its choice. The first choice's label sits above the box, the last's below it; one choice fills the
/// whole box, its label above:
/// <code>
///    Side
/// [ target ]
///    Front
/// </code>
/// A scene (AimChoicesOverlay.tscn) set on the AimIndicatorLayer, so its colors, labels (%Above, %Below: font, size,
/// outline) and gaps are styled in the editor. It never takes the mouse.
/// </summary>
[GlobalClass]
public partial class AimChoicesOverlay : Control
{
    [Export] public Color RegionColor { get; set; } = new(0f, 0f, 0f, 0.15f);
    [Export] public Color HoveredRegionColor { get; set; } = new(1f, 0.85f, 0.2f, 0.35f);
    [Export] public Color FontColor { get; set; } = new(1f, 1f, 1f, 0.75f);
    [Export] public Color HoveredFontColor { get; set; } = new(1f, 0.85f, 0.2f);
    /// <summary>Space between the box and the label above it.</summary>
    [Export] public float AboveGap { get; set; } = 4;
    /// <summary>Space between the box and the label below it.</summary>
    [Export] public float BelowGap { get; set; } = 4;

    VBoxContainer regionsBox = null!;
    Label above = null!;
    Label below = null!;
    IReadOnlyList<DropChoice> shown = [];
    readonly List<(Control Region, StyleBoxFlat Style)> regions = [];

    public override void _Ready()
    {
        regionsBox = GetNode<VBoxContainer>("%Regions");
        above = GetNode<Label>("%Above");
        below = GetNode<Label>("%Below");
        this.IgnoreMouse();
        Visible = false;
    }

    /// <summary>
    /// Shows <paramref name="choices"/> (one or two) over <paramref name="target"/> and returns the one under
    /// <paramref name="pointer"/> (global), or null between them.
    /// </summary>
    public DropChoice? Show(Control target, IReadOnlyList<DropChoice> choices, Vector2 pointer)
    {
        if(choices.Count is < 1 or > 2)
            throw new ArgumentException($"An aim offers one or two choices (above and below its target), not {choices.Count}", nameof(choices));
        Fit(target);
        if(!ReferenceEquals(choices, shown)) Build(choices);
        Visible = true;

        DropChoice? hovered = null;
        for(int i = 0; i < regions.Count; i++)
        {
            var (region, style) = regions[i];
            bool isHovered = region.GetGlobalRect().HasPoint(pointer);
            if(isHovered) hovered = shown[i];
            style.BgColor = isHovered ? HoveredRegionColor : RegionColor;
        }
        Paint(above, shown[0], hovered);
        if(shown.Count == 2) Paint(below, shown[1], hovered);
        PlaceLabels();
        return hovered;
    }

    public new void Hide()
    {
        Visible = false;
    }

    // Over the target's box on screen (a target turned on the far side still splits top to bottom on screen)
    private void Fit(Control target)
    {
        var rect = target.GetGlobalTransform() * new Rect2(Vector2.Zero, target.Size);
        var toLocal = GetParent<Control>().GetGlobalTransform().AffineInverse();
        var local = toLocal * rect;
        Position = local.Position;
        Size = local.Size;
    }

    private void Build(IReadOnlyList<DropChoice> choices)
    {
        shown = choices;
        regionsBox.FreeChildren();
        regions.Clear();
        foreach(var _ in choices)
        {
            var style = new StyleBoxFlat { BgColor = RegionColor };
            var region = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ExpandFill };
            region.AddThemeStyleboxOverride("panel", style);
            regionsBox.AddChild(region);
            regions.Add((region, style));
        }
        above.Text = choices[0].Label;
        below.Visible = choices.Count == 2;
        if(choices.Count == 2) below.Text = choices[1].Label;
    }

    private void Paint(Label label, DropChoice choice, DropChoice? hovered)
        => label.AddThemeColorOverride("font_color", ReferenceEquals(choice, hovered) ? HoveredFontColor : FontColor);

    // Centered over and under the box
    private void PlaceLabels()
    {
        var aboveSize = above.GetMinimumSize();
        above.Size = aboveSize;
        above.Position = new Vector2((Size.X - aboveSize.X) / 2, -aboveSize.Y - AboveGap);
        var belowSize = below.GetMinimumSize();
        below.Size = belowSize;
        below.Position = new Vector2((Size.X - belowSize.X) / 2, Size.Y + BelowGap);
    }
}
