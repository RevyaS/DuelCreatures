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

    private int _countValue = 0;
    public int CountValue
    {
        get => _countValue;
        protected set
        {
            _countValue = value;
            Render();
        }
    }

    [Export]
    public bool ShowCount { get; set { field = value; Render(); } } = false;

    /// <summary>
    /// The count's own turn in degrees, on top of the pile's: e.g. -90 in a pile a QuarterTurnContainer turns 90, so
    /// the number reads upright. Applied after the pile lays the count out (containers reset a child's rotation).
    /// </summary>
    [Export(PropertyHint.Range, "-180, 180, 90")]
    public float CountRotation { get; set { field = value; TurnCount(); } }

    [Export]
    public SleeveInfo SleeveInfo { get; set { field = value; Render(); } } = null!;

    private void Render()
    {
        if(!IsInsideTree() || !IsNodeReady()) return;
        FindNodes();
        CardCount.Visible = ShowCount;
        CardCount.Text = CountValue.ToString();

        TurnCount();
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
        if(what == NotificationSortChildren) TurnCount();
    }

    // Turns the count about its centre (after the container sorted it, which resets rotation)
    private void TurnCount()
    {
        if(CardCount is null || !IsInstanceValid(CardCount)) return;
        CardCount.PivotOffset = CardCount.Size / 2;
        CardCount.RotationDegrees = CountRotation;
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
