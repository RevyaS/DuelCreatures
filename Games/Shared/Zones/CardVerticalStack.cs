using ArC.CardGames;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// A pile showing its top card and, with ShowCount, how many it holds, sized by CardScale. Changing it is only for
/// subclasses, one per source: <see cref="StackZone"/> shows what its ArC zone holds.
/// </summary>
[Tool]
public abstract partial class CardVerticalStack : PanelContainer, ICardLocation
{
    CardContainer cardContainer = null!;
    PressArea PressArea = null!;
    Label CardCount = null!;

    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = SizeConstants.DefaultCardScale;

    public int CountValue { get; protected set { field = value; Render(); } }

    [Export]
    public bool ShowCount { get; set { field = value; Render(); } } = false;

    /// <summary>Where the count is: in the middle, or in the top right corner.</summary>
    [Export]
    public CountPlace CountPlace { get; set { field = value; Render(); } }

    /// <summary>In a corner: how far below the top the count starts, as a ratio of a card's height, to leave room for something above it.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01")]
    public float CountDrop { get; set { field = value; Render(); } }

    /// <summary>The count's text height.</summary>
    [Export(PropertyHint.Range, "8, 200, 1, or_greater")]
    public int CountFontSize { get; set { field = value; Render(); } } = 60;

    /// <summary>
    /// The count's own turn in degrees, on top of the pile's: e.g. -90 in a pile a QuarterTurnContainer turns 90, so
    /// the number reads upright. Applied after the pile lays the count out (containers reset a child's rotation).
    /// </summary>
    [Export(PropertyHint.Range, "-180, 180, 90")]
    public float CountRotation { get; set { field = value; PlaceCount(); } }

    [Export]
    public SleeveInfo SleeveInfo { get; set { field = value; Render(); } } = null!;

    private void Render()
    {
        if(!IsInsideTree() || !IsNodeReady()) return;
        FindNodes();
        CardCount.Visible = ShowCount;
        CardCount.Text = CountValue.ToString();

        CardCount.AddThemeFontSizeOverride("font_size", CountFontSize);
        // The container lays it out again as its place says
        QueueSort();
        cardContainer.CardScale = CardScale;
        cardContainer.SetSleeveInfo(SleeveInfo);
    }

    // Looked up on every render: a C# rebuild in the editor resets these fields on a node that is already ready.
    private void FindNodes()
    {
        CardCount = GetNode<Label>($"%{nameof(CardCount)}");
        cardContainer = GetNode<CardContainer>($"%{nameof(CardContainer)}");
        PressArea = GetNode<PressArea>($"%{nameof(PressArea)}");
    }

    public override void _Ready()
    {
        FindNodes();
        PressArea.Pressed += OnPressed;
        Render();
    }

    public override void _Notification(int what)
    {
        if(what == NotificationSortChildren) PlaceCount();
    }

    // After the container laid it out, which fills the pile with it and resets its rotation
    private void PlaceCount()
    {
        if(CardCount is null || !IsInstanceValid(CardCount)) return;
        CountPlacing.Put(CardCount, this, CountPlace, CountRotation, CountDrop * CardScale * SizeConstants.CardDefaultSize.Y);
    }

    public Card? FindCardNode(CardBase card)
    {
        var shown = cardContainer.CurrentCard;
        return shown is not null && shown.CurrentCard.IsSame(card) ? shown : null;
    }

    public Transform2D GetCardTransform(CardBase? card)
    {
        return cardContainer.GetCardGlobalTransform();
    }

    protected abstract void OnPressed();

    protected void ClearCard()
    {
        cardContainer.RemoveCardAndFree();
    }

    protected void SetCard(CardBase card)
    {
        var cardComponent = CardScenes.Create(card);
        cardContainer.AddCard(cardComponent);
    }
}
