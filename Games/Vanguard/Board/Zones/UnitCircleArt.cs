using Godot;

/// <summary>The art under a Vanguard unit circle's card: the circle and its icon. Only looks; the circle's zone is the CardSlot it's in.</summary>
[Tool]
public partial class UnitCircleArt : PanelContainer
{
    [Export] public Texture2D? Circle { get; set { field = value; Render(); } }
    [Export] public Texture2D? Icon { get; set { field = value; Render(); } }
    [Export] public Color CircleColor { get; set { field = value; Render(); } } = Colors.White;

    /// <summary>On the far side of the board: the icon turns to read upright from there. Set by the play area.</summary>
    public bool FlippedAppearance { get; set { field = value; Render(); } }

    public override void _Ready() => Render();

    private void Render()
    {
        if(!IsNodeReady()) return;
        var circle = GetNode<TextureRect>("%CircleTexture");
        circle.Texture = Circle;
        circle.Modulate = CircleColor;
        var icon = GetNode<TextureRect>("%IconTexture");
        icon.Texture = Icon;
        icon.FlipH = FlippedAppearance;
        icon.FlipV = FlippedAppearance;
    }
}
