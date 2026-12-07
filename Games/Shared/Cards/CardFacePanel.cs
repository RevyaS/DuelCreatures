using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// A panel on a card's face around some face texts (e.g. the ATK/DEF bar): shown only while the card is face up and
/// one of the texts in it has a value or one of its icons shows, so a spell shows no empty bar.
/// </summary>
[GlobalClass]
[Tool]
public partial class CardFacePanel : PanelContainer, ICardFacePart
{
    List<CardFaceText>? texts;
    List<CardFaceIcon>? icons;

    // The card fills in the texts first, then turns the parts: the texts know whether they have a value by now
    public void FaceUp(bool faceUp)
    {
        if(Engine.IsEditorHint()) return;
        Visible = faceUp && (Texts.Any(text => text.HasValue) || Icons.Any(icon => icon.IsShown));
    }

    private List<CardFaceText> Texts => texts ??= this.Descendants<CardFaceText>().ToList();
    private List<CardFaceIcon> Icons => icons ??= this.Descendants<CardFaceIcon>().ToList();
}
