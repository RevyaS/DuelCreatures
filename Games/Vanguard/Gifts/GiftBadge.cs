using Godot;

/// <summary>A gift marking a circle, on the circle's edge: its badge art or its short name in its color, and how many of it are there.</summary>
[Tool]
public partial class GiftBadge : PanelContainer
{
    [Export] public GiftLook? Look { get; set { field = value; Render(); } }
    /// <summary>How many of the gift mark the circle.</summary>
    [Export(PropertyHint.Range, "1, 9, 1")] public int Count { get; set { field = value; Render(); } } = 1;
    /// <summary>How several read; one shows no count.</summary>
    [Export] public string CountFormat { get; set { field = value; Render(); } } = "x{0}";

    /// <summary>How much darker than the gift's color it is behind the text, so the text can be read.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.05")] public float Darken { get; set { field = value; Render(); } } = 0.6f;

    public override void _Ready() => Render();

    private void Render()
    {
        if(!IsNodeReady() || Look is not { } look) return;
        var art = GetNode<TextureRect>("%Art");
        art.Texture = look.Badge;
        art.Visible = look.Badge is not null;
        var name = GetNode<Label>("%Name");
        name.Text = look.ShortName;
        name.Visible = look.Badge is null;
        // Behind the text only: the art has its own shape
        SelfModulate = look.Badge is null ? look.Color.Darkened(Darken) : Colors.Transparent;
        var count = GetNode<Label>("%Count");
        count.Text = string.Format(CountFormat, Count);
        count.Visible = Count > 1;
    }
}
