using Godot;

[Tool]
public partial class BackgroundRect : MarginContainer
{
    ColorRect ColorRect = null!;
    TextureRect TextureRect = null!;
    MarginContainer MarginContainer = null!;

    [Export]
    public Color Color { get; set { field = value; Render(); } } = Colors.White;

    [Export]
    public Texture2D Texture { get; set { field = value; Render(); } } = null!;

    [Export]
    public bool TextureMode { get; set { field = value; Render(); } } = false;

    [Export]
    public int MarginLeft { get; set { field = value; Render(); } } = 0;

    [Export]
    public int MarginRight { get; set { field = value; Render(); } } = 0;

    [Export]
    public int MarginTop { get; set { field = value; Render(); } } = 0;

    [Export]
    public int MarginBottom { get; set { field = value; Render(); } } = 0;

    private void Render()
    {
        if(!IsNodeReady()) return;
        FindNodes();
        MarginContainer.AddThemeConstantOverride("margin_left", MarginLeft);
        MarginContainer.AddThemeConstantOverride("margin_right", MarginRight);
        MarginContainer.AddThemeConstantOverride("margin_top", MarginTop);
        MarginContainer.AddThemeConstantOverride("margin_bottom", MarginBottom);
        ColorRect.Modulate = Color;
        TextureRect.Texture = Texture;
        ColorRect.Visible = !TextureMode;
        TextureRect.Visible = TextureMode;
    }

    // Looked up on every render: a C# rebuild in the editor resets these fields on a node that is already ready.
    private void FindNodes()
    {
        ColorRect = GetNode<ColorRect>($"%{nameof(ColorRect)}");
        TextureRect = GetNode<TextureRect>($"%{nameof(TextureRect)}");
        MarginContainer = GetNode<MarginContainer>($"%{nameof(MarginContainer)}");
    }

    public override void _Ready() => Render();
}
