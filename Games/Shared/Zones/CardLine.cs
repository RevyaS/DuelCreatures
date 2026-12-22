using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

[Tool]
public partial class CardLine : PanelContainer, ICardLocation
{
    protected HBoxNodeContainer Container = null!;
    protected IChildManagerComponent ContainerNodeManager => Container;    
    // A plain Control: in the editor it can still be a script placeholder, so only the game casts it
    protected Control DropArea = null!;
    ColorRect BG = null!;

    public int CardCount => Container.GetChildCount<CardContainer>();

    private ComponentInputState inputState = ComponentInputState.None;
    [Export]
    public bool Droppable
    {
        get => inputState == ComponentInputState.Droppable;
        set
        {
            SetState(ComponentInputState.Droppable, value);
            Render();
        }
    }

    // Size of every card in the line; the line's height (and width, unless it overlaps) follows
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = SizeConstants.DefaultCardScale;

    // Gap between cards as a fraction of a card's width, so it follows CardScale
    // (e.g. -0.37 overlaps each card by 37%). Lines that overlap to fit start from this.
    [Export(PropertyHint.Range, "-0.95, 1.0, 0.01, or_greater")]
    public float Spacing { get; set { field = value; Render(); } } = 0;

    [Export]
    public bool Shrinks { get; set { field = value; Render(); } } = false;

    [Export]
    public bool Draggable { get; set { field = value; Render(); } } = false;

    [Export]
    public BoxContainer.AlignmentMode Alignment { get; set { field = value; Render(); } } = BoxContainer.AlignmentMode.Begin;

    [Export]
    public bool ShowBackground { get; set { field = value; Render(); } } = true;

    // Rotates every card 180 degrees
    [Export]
    public bool FlippedAppearance { get; set { field = value; Render(); } } = false;

    // Optional per-card veto on top of Draggable (e.g. intercepting units in the guard zone)
    public Predicate<Card>? CanDragCard { get; set { field = value; Render(); } } = null;

    // Optional per-card border color (e.g. green for intercepting units in the guard zone)
    public Func<Card, Color?>? OutlineCard { get; set { field = value; Render(); } } = null;

    // Optional extra per-card setup, applied with the rest (e.g. shield values in the guard zone)
    public Action<Card>? DecorateCard { get; set { field = value; Render(); } } = null;

    // Re-applies the line's card setup, e.g. after what DecorateCard reads changed
    public void Refresh()
    {
        Render();
    }

    [Export]
    public SleeveInfo SleeveInfo { get; set { field = value; Render(); } } = null!;

    public override void _Ready()
    {
        Container = GetNode<HBoxNodeContainer>($"%{nameof(Container)}");
        Container.ChildEnteredTree += OnContainerChildEntered;
        Container.ChildExitingTree += OnContainerChildExiting;
        ContainerNodeManager.ApplyToChildren<CardContainer>(SubscribeContainer);

        DropArea = GetNode<Control>($"%{nameof(DropArea)}");
        if(!Engine.IsEditorHint()) ((DropArea)DropArea).CardDropped += OnCardDropped;
        BG = GetNode<ColorRect>($"%{nameof(BG)}");

        OnComponentsSet();
        Render();
    }

    private void OnCardDropped(Card card)
    {
        CardDropped?.Invoke(card);
    }

    private void OnCardDragging(CardBaseComponent component)
    {
        CardDragging?.Invoke(component);
    }

    // The line only talks to its containers; the containers (re)wire whichever
    // card they currently hold, so cards can move between slots freely
    private void OnContainerChildEntered(Node node)
    {
        if(node is CardContainer container)
        {
            SubscribeContainer(container);
            ConfigureContainer(container);
        }
    }

    private void OnContainerChildExiting(Node node)
    {
        if(node is CardContainer container)
        {
            container.CardAdded -= ApplyCardState;
            container.CardDragging -= OnCardDragging;
            container.CardDragCancelled -= OnCardDragCancelled;
            container.CardPressed -= OnCardPressed;
            container.CardLongPressed -= OnCardLongPressed;
        }
    }

    private void SubscribeContainer(CardContainer container)
    {
        container.CardAdded += ApplyCardState;
        container.CardDragging += OnCardDragging;
        container.CardDragCancelled += OnCardDragCancelled;
        container.CardPressed += OnCardPressed;
        container.CardLongPressed += OnCardLongPressed;
    }

    // Applies the line's properties to a slot; the slot passes them on to its card
    private void ConfigureContainer(CardContainer container)
    {
        container.CardScale = CardScale;
        container.Draggable = Draggable;
        container.FlippedAppearance = FlippedAppearance;
        container.SetSleeveInfo(SleeveInfo);
    }

    // Runs after the slot has applied its properties, both when a card arrives
    // and on every render
    private void ApplyCardState(Card card)
    {
        ConfigureCard(card);
        if(CanDragCard is not null && !CanDragCard(card))
        {
            card.Draggable = false;
        }
        card.Outline = OutlineCard?.Invoke(card);
        DecorateCard?.Invoke(card);
    }

    // Line-wide card state that isn't a slot property. Runs when a card arrives
    // and on every render; don't put one-off "on add" rules here
    protected virtual void ConfigureCard(Card card)
    {
    }

    protected virtual void OnComponentsSet()
    {
    }

    protected void Render()
    {
        if(!IsInsideTree() || !IsNodeReady()) return;
        RenderCore();
    }

    protected virtual void RenderCore()
    {
        Container.Alignment = Alignment;
        DropArea.Visible = Droppable;
        BG.Visible = ShowBackground;

        ContainerNodeManager.ApplyToChildren<CardContainer>(container =>
        {
            ConfigureContainer(container);
            if(container.CurrentCard is not null)
            {
                ApplyCardState(container.CurrentCard);
            }
        });

        // After the containers are updated, since separation can depend on their sizes
        Container.RemoveThemeConstantOverride("separation");
        Container.AddThemeConstantOverride("separation", CalculateSeparation());

        if(Shrinks)
        {
            ResetSize();
        }
    }

    protected virtual int CalculateSeparation()
    {
        return Mathf.RoundToInt(Spacing * SizeConstants.CardDefaultSize.X * CardScale);
    }

    private void SetState(ComponentInputState newState, bool value)
    {
        if(!value)
        {
            inputState = ComponentInputState.None;
        } else
        {
            inputState = newState;
        }
    }

    private void OnCardLongPressed(Card card)
    {
        CardLongPressed?.Invoke(card);
    }

    private void OnCardDragCancelled(CardBaseComponent component)
    {
        CardDragCancelled?.Invoke(component);
    }

    private void OnCardPressed(Card card)
    {
        CardPressed?.Invoke(card);
    }

    public Card? FindCardNode(CardBase card)
    {
        return GetNonEmptyCards().FirstOrDefault(node => ReferenceEquals(node.CurrentCard, card));
    }

    public Transform2D GetCardTransform(CardBase? card)
    {
        var node = card is null ? null : FindCardNode(card);
        return node?.GetGlobalTransform() ?? GetNextSlotTransform();
    }

    // Where the next card added to this line would sit
    protected virtual Transform2D GetNextSlotTransform()
    {
        var last = Container.GetChildren<CardContainer>().LastOrDefault();
        return last?.GetCardGlobalTransform() ?? CardPlacement.Centered(Container, CardScale);
    }

    public Card? FindCard(Func<Card, bool> predicate)
    {
        return GetCards().FirstOrDefault(predicate);
    }

    public IEnumerable<Card> GetCards()
    {
        return Container.GetChildren<CardContainer>()
            .Select(cont => cont.CurrentCard!);
    }

    public IEnumerable<Card> GetNonEmptyCards()
    {
        return Container.GetChildren<CardContainer>()
            .Where(cont => cont.HasCard)
            .Select(cont => cont.CurrentCard!);
    }

    public IEnumerable<Card> GetFaceUpCards()
    {
        return GetNonEmptyCards().Where(x => x.IsFront);
    }

    public event Action<CardBaseComponent>? CardDragging;
    public event Action<CardBaseComponent>? CardDragCancelled;
    public event Action<Card>? CardDropped;
    public event Action<Card>? CardPressed;
    public event Action<Card>? CardLongPressed;
}
