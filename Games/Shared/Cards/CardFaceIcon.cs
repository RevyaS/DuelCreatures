using Godot;

/// <summary>
/// An icon on a card's face (a trigger, a counter mark), filled in by the game's card script, which finds it by its
/// unique name: <see cref="Show(bool)"/> keeps the scene's texture, <see cref="Show(Texture2D?)"/> sets one; hidden
/// when not shown or while the card is face down. Size and position are the TextureRect's, set in the scene.
/// </summary>
[GlobalClass]
[Tool]
public partial class CardFaceIcon : TextureRect, ICardFacePart
{
    bool shown = true;
    bool faceUp = true;

    /// <summary>Whether the card it was last shown with has this icon.</summary>
    public bool IsShown => shown;

    /// <summary>Shows or hides the icon as the scene draws it (e.g. a counter mark only on counter cards).</summary>
    public void Show(bool shown)
    {
        this.shown = shown;
        Refresh();
    }

    /// <summary>Shows <paramref name="texture"/>, or hides when it's null (e.g. a card's trigger icon).</summary>
    public void Show(Texture2D? texture)
    {
        Texture = texture;
        Show(texture is not null);
    }

    public void FaceUp(bool faceUp)
    {
        this.faceUp = faceUp;
        Refresh();
    }

    // In the editor the card scene keeps its placeholder icon, to place and style the part
    private void Refresh()
    {
        if(Engine.IsEditorHint()) return;
        Visible = shown && faceUp;
    }
}
