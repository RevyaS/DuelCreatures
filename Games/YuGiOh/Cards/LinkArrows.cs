using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// A Link Monster's arrows, drawn around the edge of the card: the ones it has in <see cref="LitColor"/>, the others in
/// <see cref="UnlitColor"/>. Hidden on any other card and while the card is face down.
/// </summary>
[GlobalClass]
[Tool]
public partial class LinkArrows : Control, ICardFacePart
{
    /// <summary>Each arrow's length, as a ratio of the card's width.</summary>
    [Export(PropertyHint.Range, "0.0, 0.4, 0.005")] public float ArrowSize { get; set { field = value; QueueRedraw(); } } = 0.12f;
    /// <summary>Each arrow's width, as a ratio of its length.</summary>
    [Export(PropertyHint.Range, "0.2, 4.0, 0.05")] public float ArrowWidth { get; set { field = value; QueueRedraw(); } } = 1.6f;
    /// <summary>How far inside the card's edge the arrows' tips are, as a ratio of the card's width; negative sticks out.</summary>
    [Export(PropertyHint.Range, "-0.2, 0.2, 0.005")] public float Inset { get; set { field = value; QueueRedraw(); } } = 0.02f;
    [Export] public Color LitColor { get; set { field = value; QueueRedraw(); } } = new(1f, 0.25f, 0.1f);
    [Export] public Color UnlitColor { get; set { field = value; QueueRedraw(); } } = new(0f, 0f, 0f, 0.35f);

    // In the editor, a few, to see both colours
    IReadOnlyCollection<LinkArrow> arrows = Engine.IsEditorHint() ? [ LinkArrow.Top, LinkArrow.BottomLeft, LinkArrow.BottomRight ] : [];
    bool faceUp = true;

    /// <summary>Whether the card it was last shown with has arrows.</summary>
    public bool HasArrows => arrows.Count > 0;

    /// <summary>Shows <paramref name="arrows"/>; none for a card that isn't a Link Monster.</summary>
    public void Show(IReadOnlyCollection<LinkArrow> arrows)
    {
        this.arrows = arrows;
        Refresh();
    }

    // Stays on the card in play
    public bool IsStat => false;

    public void FaceUp(bool faceUp)
    {
        this.faceUp = faceUp;
        Refresh();
    }

    private void Refresh()
    {
        if(Engine.IsEditorHint()) return;
        Visible = faceUp && HasArrows;
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach(var arrow in System.Enum.GetValues<LinkArrow>())
        {
            var side = SideOf(arrow);
            var direction = side.Normalized();
            var length = ArrowSize * Size.X;
            var tip = Size / 2 + side * (Size / 2 - Vector2.One * Inset * Size.X);
            var back = tip - direction * length;
            var half = direction.Orthogonal() * length * ArrowWidth / 2;
            if(length > 0) DrawColoredPolygon([ tip, back + half, back - half ], arrows.Contains(arrow) ? LitColor : UnlitColor);
        }
    }

    // Where on the card: -1 left or top, 1 right or bottom
    private static Vector2 SideOf(LinkArrow arrow) => arrow switch
    {
        LinkArrow.TopLeft => new(-1, -1),
        LinkArrow.Top => new(0, -1),
        LinkArrow.TopRight => new(1, -1),
        LinkArrow.Left => new(-1, 0),
        LinkArrow.Right => new(1, 0),
        LinkArrow.BottomLeft => new(-1, 1),
        LinkArrow.Bottom => new(0, 1),
        LinkArrow.BottomRight => new(1, 1),
        _ => throw new System.NotSupportedException($"Where is the {arrow} arrow?"),
    };
}
