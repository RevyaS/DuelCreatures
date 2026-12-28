using Godot;

/// <summary>
/// The faces of a vanguard and its Legion mate as one box, over the vanguard's card: each art fills half of it, trimmed where the two
/// meet and at the box's sides. As high as the card, <see cref="BoxWidth"/> wide.
/// </summary>
[Tool]
public partial class LegionBox : ColorRect
{
    /// <summary>The box's width, in card widths (1.4 is as wide as a card is high, a unit circle's room).</summary>
    [Export(PropertyHint.Range, "1, 2, 0.01")] public float BoxWidth { get; set { field = value; Arrange(); } } = 1.4f;
    /// <summary>How far apart the middles of the two arts are, in card widths: less brings the units closer, trimming more where they meet and less at the sides.</summary>
    [Export(PropertyHint.Range, "0.2, 1.4, 0.01")] public float Separation { get; set { field = value; Arrange(); } } = 0.7f;
    /// <summary>The border around both, in the card's own pixels.</summary>
    [Export(PropertyHint.Range, "0, 60, 1")] public float FrameWidth { get; set { field = value; Arrange(); } } = 20;
    /// <summary>The vanguard is on the left, its mate on the right; off, the other way around.</summary>
    [Export] public bool LeaderOnLeft { get; set { field = value; Arrange(); } } = true;

    /// <summary>How far the box reaches past each side of the card, in the card's own pixels.</summary>
    public float Overhang => SizeConstants.CardDefaultSize.X * (BoxWidth - 1) / 2;

    public override void _Ready() => Arrange();

    /// <summary>Shows both arts; <paramref name="empty"/> is seen where a card has none.</summary>
    public void Show(Texture2D? leader, Texture2D? mate, Color empty)
    {
        Fill("%LeaderArt", leader, empty);
        Fill("%MateArt", mate, empty);
        Visible = true;
    }

    private void Fill(string path, Texture2D? art, Color empty)
    {
        var rect = GetNode<TextureRect>(path);
        rect.Texture = art;
        rect.GetParent().GetNode<ColorRect>("Empty").Color = empty;
    }

    private void Arrange()
    {
        if(!IsNodeReady()) return;
        var card = SizeConstants.CardDefaultSize;
        Position = new(-Overhang, 0);
        Size = new(card.X * BoxWidth, card.Y);
        Place(GetNode<Control>("%LeaderHalf"), GetNode<Control>("%LeaderArt"), LeaderOnLeft);
        Place(GetNode<Control>("%MateHalf"), GetNode<Control>("%MateArt"), !LeaderOnLeft);
    }

    // The half cuts off what of the art lies outside it
    private void Place(Control half, Control art, bool left)
    {
        var card = SizeConstants.CardDefaultSize;
        half.Position = new(left ? FrameWidth : Size.X / 2, FrameWidth);
        half.Size = new(Size.X / 2 - FrameWidth, Size.Y - FrameWidth * 2);
        var middle = Size.X / 2 + card.X * Separation / 2 * (left ? -1 : 1);
        art.Size = card;
        art.Position = new Vector2(middle - card.X / 2, 0) - half.Position;
    }
}
