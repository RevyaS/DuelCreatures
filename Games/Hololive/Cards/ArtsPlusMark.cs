using Godot;

/// <summary>
/// The Arts+ a member has, as an outline around its card and a tag with the amount (%Value), hidden at none. The tag is at the
/// top of the card as seen on the screen and reads upright, whichever way the card or its side of the board is turned: it's in
/// %Turned, which turns back. It stays on the card where the slot shows the stats: the outline is the card's.
/// </summary>
[GlobalClass]
[Tool]
public partial class ArtsPlusMark : Control, ICardFacePart
{
    /// <summary>The tag's text: {0} is the amount.</summary>
    [Export] public string ValueFormat { get; set { field = value; Render(); } } = "Arts +{0}";

    /// <summary>Editor only: the amount shown there; 0 hides it.</summary>
    [ExportGroup("Editor preview")]
    [Export] public int SampleAmount { get; set { field = value; Render(); } } = 20;

    bool ICardFacePart.IsStat => false;

    int amount;
    bool faceUp = true;

    public override void _Ready()
    {
        // The card turns as it rests, and the far side of the board is turned
        SetNotifyTransform(true);
        Resized += Turn;
        Render();
    }

    public override void _Notification(int what)
    {
        if(what == NotificationTransformChanged && IsNodeReady()) Turn();
    }

    public void Show(int newAmount)
    {
        amount = newAmount;
        Render();
    }

    public void FaceUp(bool faceUp)
    {
        this.faceUp = faceUp;
        Render();
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        var shown = Engine.IsEditorHint() ? SampleAmount : amount;
        Visible = faceUp && shown > 0;
        GetNode<Label>("%Value").Text = string.Format(ValueFormat, shown);
        Turn();
    }

    // As big as the card looks on the screen: sideways, its width is the card's height
    private void Turn()
    {
        var turned = GetNode<Control>("%Turned");
        var quarters = Mathf.RoundToInt(GetGlobalTransform().Rotation / (Mathf.Pi / 2));
        turned.Size = quarters % 2 == 0 ? Size : new(Size.Y, Size.X);
        turned.Position = (Size - turned.Size) / 2;
        turned.PivotOffset = turned.Size / 2;
        turned.Rotation = -quarters * Mathf.Pi / 2;
    }
}
