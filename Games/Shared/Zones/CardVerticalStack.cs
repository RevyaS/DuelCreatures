using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

// A pile showing its top card (deck, drop zone), sized by CardScale
[Tool]
public partial class CardVerticalStack : PanelContainer, ICardLocation
{
    CardContainer cardContainer = null!;
    PressArea PressArea = null!;
    Label CardCount = null!;

    private float _cardScale = SizeConstants.DefaultCardScale;
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale
    {
        get => _cardScale;
        set
        {
            _cardScale = value;
            Render();
        }
    }

    private int _countValue = 0;
    public int CountValue
    {
        get => _countValue;
        set
        {
            _countValue = value;
            Render();
        }
    }

    private bool _showCount = false;
    [Export]
    public bool ShowCount
    {
        get => _showCount;
        set
        {
            _showCount = value;
            Render();
        }
    }

    private float _countRotation;
    /// <summary>
    /// The count's own turn in degrees, on top of the pile's: e.g. -90 in a pile a QuarterTurnContainer turns 90, so
    /// the number reads upright. Applied after the pile lays the count out (containers reset a child's rotation).
    /// </summary>
    [Export(PropertyHint.Range, "-180, 180, 90")]
    public float CountRotation
    {
        get => _countRotation;
        set
        {
            _countRotation = value;
            TurnCount();
        }
    }

    private SleeveInfo _sleeveInfo = null!;
    [Export]
    public SleeveInfo SleeveInfo
    {
        get => _sleeveInfo;
        set
        {
            _sleeveInfo = value;
            Render();
        }
    }

    protected virtual void BeforeRender() {}

    protected void Render()
    {
        if(!IsInsideTree() || !IsNodeReady()) return;
        FindNodes();
        BeforeRender();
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
        return shown is not null && ReferenceEquals(shown.CurrentCard, card) ? shown : null;
    }

    public Transform2D GetCardTransform(CardBase? card)
    {
        return cardContainer.GetCardGlobalTransform();
    }

    protected virtual void OnPressed()
    {
    }

    public void ClearCard()
    {
        cardContainer.RemoveCardAndFree();
    }
    public void SetCard(CardBase card)
    {
        var cardComponent = CardScenes.Create(card);
        cardContainer.AddCard(cardComponent);
    }
}
