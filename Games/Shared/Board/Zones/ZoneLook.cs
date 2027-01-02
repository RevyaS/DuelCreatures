using Godot;

/// <summary>How zones show what can be clicked: one for every zone (ZoneLook.tres, set in the zone scenes), or a board's own.</summary>
[Tool]
[GlobalClass]
public partial class ZoneLook : Resource
{
    /// <summary>The border of a zone that can be clicked.</summary>
    [Export] public Color HighlightColor { get; set { field = value; EmitChanged(); } } = new(1f, 0.85f, 0.2f);
    [Export] public float HighlightWidth { get; set { field = value; EmitChanged(); } } = 4;
    /// <summary>The outline of a card that can be clicked.</summary>
    [Export] public Color CardHighlightColor { get; set { field = value; EmitChanged(); } } = new(1f, 0.85f, 0.2f);
    /// <summary>How wide the tag on a selected card is, against the card's width.</summary>
    [Export(PropertyHint.Range, "0.1, 2, 0.05, or_greater")] public float SelectedTagWidth { get; set { field = value; EmitChanged(); } } = 0.9f;
}
