using ArC.CardGames.Skills;
using Godot;

/// <summary>
/// The small window a tapped keyword opens: its name (%KeywordName) and what it means (%Meaning), next to the finger.
/// A tap anywhere else closes it (a PopupPanel). Styled in KeywordPopup.tscn.
/// </summary>
[GlobalClass]
public partial class KeywordPopup : PopupPanel
{
    /// <summary>Where the window sits from the tap (right and below by default).</summary>
    [Export] public Vector2I Offset { get; set; } = new(16, 16);
    /// <summary>The widest the window gets; longer meanings wrap.</summary>
    [Export] public int MaxWidth { get; set; } = 600;

    Label name = null!;
    Label meaning = null!;

    public override void _Ready()
    {
        name = GetNode<Label>("%KeywordName");
        meaning = GetNode<Label>("%Meaning");
    }

    /// <summary>Opens on <paramref name="keyword"/>, at <paramref name="at"/> (the tap, in the viewport), kept inside the screen.</summary>
    public void ShowKeyword(Keyword keyword, Vector2 at)
    {
        name.Text = keyword.Name;
        meaning.Text = keyword.Meaning;
        meaning.CustomMinimumSize = new Vector2(MaxWidth, 0);
        Size = Vector2I.Zero;
        var size = (Vector2I)GetContentsMinimumSize();
        var screen = (Vector2I)GetViewport().GetVisibleRect().Size;
        var position = (Vector2I)at + Offset;
        position.X = Mathf.Clamp(position.X, 0, Mathf.Max(0, screen.X - size.X));
        position.Y = Mathf.Clamp(position.Y, 0, Mathf.Max(0, screen.Y - size.Y));
        Popup(new Rect2I(position, size));
    }
}
