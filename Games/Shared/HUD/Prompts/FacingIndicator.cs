using Godot;

/// <summary>
/// How a card offered to pick will face: %FaceDown, %FaceUp or neither shows over it (<see cref="FacingMark"/>). The root
/// covers the card at its full size (300x420, scaled with it); each state is a node to design freely.
/// </summary>
[Tool]
public partial class FacingIndicator : Control
{
    Control? faceDown, faceUp;
    Control FaceDown => faceDown ??= GetNode<Control>("%FaceDown");
    Control FaceUp => faceUp ??= GetNode<Control>("%FaceUp");

    FacingMark mark;

    public override void _Ready()
    {
        // Its own scene shows both states in the editor
        if(!Engine.IsEditorHint() || mark != FacingMark.None) Mark = mark;
    }

    public FacingMark Mark
    {
        get => mark;
        set
        {
            mark = value;
            Visible = value != FacingMark.None;
            if(!IsNodeReady()) return;
            FaceDown.Visible = value == FacingMark.FaceDown;
            FaceUp.Visible = value == FacingMark.FaceUp;
        }
    }
}
