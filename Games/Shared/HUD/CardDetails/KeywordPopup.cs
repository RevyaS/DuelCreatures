using ArC.CardGames.Skills;
using Godot;

/// <summary>
/// The small window a tapped keyword opens: its name (%KeywordName) and what it means (%Meaning), just above the tapped
/// keyword (below it when there's no room above). A tap anywhere else closes it (a PopupPanel). Styled in KeywordPopup.tscn.
/// </summary>
[GlobalClass]
public partial class KeywordPopup : PopupPanel
{
    /// <summary>The space between the tap and the window's bottom edge (its top edge when it opens below).</summary>
    [Export] public int Gap { get; set; } = 24;
    /// <summary>The widest the window gets; longer meanings wrap.</summary>
    [Export] public int MaxWidth { get; set; } = 600;

    Label name = null!;
    Label meaning = null!;

    public override void _Ready()
    {
        name = GetNode<Label>("%KeywordName");
        meaning = GetNode<Label>("%Meaning");
    }

    /// <summary>Opens on <paramref name="keyword"/>, above <paramref name="at"/> (the tap, in the viewport), kept inside the screen.</summary>
    public void ShowKeyword(Keyword keyword, Vector2 at)
    {
        name.Text = keyword.Name;
        meaning.Text = keyword.Meaning;
        meaning.CustomMinimumSize = new Vector2(MaxWidth, 0);
        // A wrapping label measures its lines at its current width: laid out at the window's width first, so the first
        // opening isn't measured one word per line
        meaning.Size = new Vector2(MaxWidth, meaning.Size.Y);
        // and measured again: the height it had at its old width is remembered
        meaning.UpdateMinimumSize();
        Size = Vector2I.Zero;
        var size = (Vector2I)GetContentsMinimumSize();
        // The screen the window opens on (this window's own viewport is the window itself)
        var screen = (Vector2I)GetParent<Node>().GetViewport().GetVisibleRect().Size;
        var tap = (Vector2I)at;
        var above = tap.Y - Gap - size.Y;
        var position = new Vector2I(tap.X - size.X / 2, above >= 0 ? above : tap.Y + Gap);
        position.X = Mathf.Clamp(position.X, 0, Mathf.Max(0, screen.X - size.X));
        position.Y = Mathf.Clamp(position.Y, 0, Mathf.Max(0, screen.Y - size.Y));
        Popup(new Rect2I(position, size));
    }
}
