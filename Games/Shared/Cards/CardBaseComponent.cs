using System;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// How a card looks: its art, back, border and outline. It takes no input: presses go through it to what's beneath, unless
/// a <see cref="CardInput"/> is put on it.
/// </summary>
[Tool]
public abstract partial class CardBaseComponent : Control
{
    MarginContainer Face = null!;
    ColorRect FaceColor = null!;
    TextureRect Front = null!;
    BackgroundRect Back = null!;

    // The card stays where it is but can't be seen while a copy of it is dragged around.
    // Transparent rather than hidden: a hidden control loses the press it's tracking.
    public bool CurrentlyDragged
    {
        get;
        set
        {
            field = value;
            Modulate = value ? Colors.Transparent : Colors.White;
        }
    }

    /// <summary>
    /// Art wider than it is tall (e.g. Weiss Schwarz's climaxes) is turned a quarter in <see cref="LandscapeArtTurn"/>,
    /// so it fills the upright card instead of being cropped.
    /// </summary>
    [Export] public bool TurnLandscapeArt { get; set; }
    [Export] public ClockDirection LandscapeArtTurn { get; set; } = ClockDirection.Clockwise;
    [Export]
    public Texture2D Texture { get; set { field = value; Render(); } } = null!;

    [Export]
    public Color FaceColorValue { get; set { field = value; Render(); } } = Color.Color8(19, 80, 146);

    [Export]
    public bool IsFront { get; set { field = value; Render(); } } = true;

    [Export]
    public SleeveInfo SleeveInfo { get; set { field = value; Render(); } } = null!;

    ColorRect Border = null!;
    // Drawn over the card while it has an outline: the Border itself is covered by the face and the back
    ReferenceRect OutlineRect = null!;

    /// <summary>How thick the <see cref="Outline"/> is, in the card's own pixels; all of it lies inside the card.</summary>
    [Export(PropertyHint.Range, "1, 60, 1")] public float OutlineWidth { get; set { field = value; Render(); } } = 20;

    Color defaultBorderColor = Colors.Black;

    // Colors the card's border (e.g. to mark intercepting units); null for the normal border
    public Color? Outline { get; set { field = value; Render(); } }

    public override void _Ready()
    {
        CustomMinimumSize = SizeConstants.CardDefaultSize;
        FindNodes();

        // Whatever its scene draws with; the card itself is set in the scene, since a CardInput may already be on it
        if(!Engine.IsEditorHint()) foreach(var part in GetChildren()) part.IgnoreMouse();
        Render();
    }

    // The nodes the card draws with. Found again when they're missing: in the editor, rebuilding the C# project resets
    // a [Tool] script's fields while the node stays ready, and _Ready doesn't run again
    bool nodesFound;

    /// <summary>Finds the scene's nodes this card draws with; a subclass finds its own too (calling base first).</summary>
    protected virtual void FindNodes()
    {
        Face = GetNode<MarginContainer>($"%{nameof(Face)}");
        FaceColor = GetNode<ColorRect>($"%{nameof(FaceColor)}");
        Front = GetNode<TextureRect>($"%{nameof(Front)}");
        Back = GetNode<BackgroundRect>($"%{nameof(Back)}");
        Border = GetNode<ColorRect>($"%{nameof(Border)}");
        defaultBorderColor = Border.Color;
        OutlineRect = GetNode<ReferenceRect>("%Outline");
        nodesFound = true;
    }

    protected void Render()
    {
        if(!IsNodeReady()) return;
        if(!nodesFound) FindNodes();
        RenderCore();
    }

    protected virtual void RenderCore()
    {
        Face.Visible = IsFront;
        FaceColor.Color = FaceColorValue;
        Front.Texture = TurnLandscapeArt ? TurnedArt.Of(Texture, LandscapeArtTurn) : Texture;
        Border.Color = Outline ?? defaultBorderColor;
        OutlineRect.Visible = Outline is not null;
        if(Outline is { } outline) OutlineRect.BorderColor = outline;
        OutlineRect.BorderWidth = OutlineWidth;
        // A ReferenceRect draws its border half outside itself
        OutlineRect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, margin: Mathf.CeilToInt(OutlineWidth / 2));

        SetSleeveInfo(SleeveInfo);
    }

    /// <summary>The art fills the whole card: none of the face's color shows around it.</summary>
    public void FillWithArt()
    {
        var frame = GetNode<TextureRect>($"%{nameof(Front)}").GetParent<MarginContainer>();
        foreach(var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            frame.AddThemeConstantOverride(side, 0);
    }

    public void SetSleeveInfo(SleeveInfo sleeveInfo)
    {
        if(sleeveInfo is null) return;

        Back.MarginBottom = sleeveInfo.MarginBottom;
        Back.MarginTop = sleeveInfo.MarginTop;
        Back.MarginLeft = sleeveInfo.MarginLeft;
        Back.MarginRight = sleeveInfo.MarginRight;
        switch(sleeveInfo)
        {
            case ColorSleeveInfo colorSleeveInfo:
                Back.Color = colorSleeveInfo.Color;
                Back.TextureMode = false;
                break;
            case TextureSleeveInfo textureSleeveInfo:
                Back.Texture = textureSleeveInfo.Texture;
                Back.TextureMode = true;
                break;
        }
    }

    public abstract CardBaseComponent CreateClone();
}
