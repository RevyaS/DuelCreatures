using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// How many cheers of one <see cref="CheerColor"/> are attached to a member, on its card: the card scene has one pill
/// per colour, so several colours sit side by side without mixing. Hidden while there are none or the card is face
/// down. Its look (background, image) is the scene's; the count goes in its Count label (a child; every pill has one).
/// </summary>
[GlobalClass]
[Tool]
public partial class CheerPill : PanelContainer, ICardFacePart
{
    [Export] public HololiveColor CheerColor { get; set; }

    [Export] public Texture2D CheerImage { get; set; } = null!;

    Label? count;
    TextureRect? image;
    int shown;
    bool faceUp = true;

    Label Count => count ??= GetNode<Label>("Image/Count");
    TextureRect Image => image ??= GetNode<TextureRect>("Image");

    /// <summary>Shows <paramref name="cheers"/> (none hides the pill).</summary>
    public void Show(int cheers)
    {
        shown = cheers;
        Count.Text = cheers.ToString();
        Image.Texture = CheerImage;
        Refresh();
    }

    public void FaceUp(bool faceUp)
    {
        this.faceUp = faceUp;
        Refresh();
    }

    // In the editor the card scene keeps every pill showing, to place and style them
    void Refresh()
    {
        if(Engine.IsEditorHint()) return;
        Visible = faceUp && shown > 0;
    }
}
