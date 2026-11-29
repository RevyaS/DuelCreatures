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

    private Texture2D? _cheerImage;
    /// <summary>The cheer's image, shown in the pill's Image (in the editor too, as soon as it's set).</summary>
    [Export]
    public Texture2D? CheerImage
    {
        get => _cheerImage;
        set
        {
            _cheerImage = value;
            Render();
        }
    }

    Label? count;
    TextureRect? image;
    int shown;
    bool faceUp = true;

    // Looked up when used: in the editor, rebuilding the C# project resets these fields while the node stays ready
    Label Count => count ??= GetNode<Label>("Image/Count");
    TextureRect Image => image ??= GetNode<TextureRect>("Image");

    public override void _Ready() => Render();

    /// <summary>Shows <paramref name="cheers"/> (none hides the pill).</summary>
    public void Show(int cheers)
    {
        shown = cheers;
        Render();
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        Image.Texture = _cheerImage;
        // In the editor the scene keeps its placeholder count, to place and style it
        if(!Engine.IsEditorHint()) Count.Text = shown.ToString();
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
