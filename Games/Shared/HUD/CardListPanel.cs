using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

public partial class CardListPanel : PanelContainer, ICollapsiblePrompt
{
    public Control SwipeArea => this;
    public bool IsShowing => IsVisibleInTree();

    Label Title = null!, Amount = null!;
    HFlowNodeContainer CardContainerList = null!;
    IChildManagerComponent CardContainerManager = null!;

    // Size of the listed cards; cards moved in take this scale
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = SizeConstants.DefaultCardScale;

    public override void _Ready()
    {
        Title = GetNode<Label>($"%{nameof(Title)}");
        Amount = GetNode<Label>($"%{nameof(Amount)}");
        CardContainerList = GetNode<HFlowNodeContainer>($"%{nameof(CardContainerList)}");
        CardContainerManager = CardContainerList;
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        CardContainerManager.ApplyToChildren<CardContainer>(ConfigureContainer);
    }

    private void ConfigureContainer(CardContainer container)
    {
        container.TakesPresses = true;
        container.CardScale = CardScale;
    }

    public void Setup(string title, IEnumerable<CardBase> cardsToShow)
    {
        var cards = cardsToShow.ToList();
        Title.Text = title;
        Amount.Text = $"({cards.Count})";
        // Freed now, not queued: the list's children are the new cards as soon as this returns (ShownCards)
        CardContainerList.FreeChildren();
        foreach(var card in cards)
        {
            AddCard(CardScenes.Create(card));
        }
    }

    private void AddCard(Card card)
    {
        CardContainer container = new();
        ConfigureContainer(container);
        container.AddCard(card);
        container.CardPressed += OnCardPressed;
        CardContainerList.AddChild(container);
    }

    private void OnCardPressed(Card card)
    {
        CardPressed?.Invoke(card);
    }

    /// <summary>The card nodes shown, in the order they were given (the same card given twice is two nodes).</summary>
    public IReadOnlyList<Card> ShownCards => CardContainerList.GetChildren<CardContainer>()
        .Where(container => container.CurrentCard is not null)
        .Select(container => container.CurrentCard!)
        .ToList();

    public event Action<Card>? CardPressed;
}
