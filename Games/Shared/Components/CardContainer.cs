using System;
using DuelCreatures.Data;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

[Tool]
[GlobalClass]
[Icon("res://Assets/Icons/Control.svg")]
public partial class CardContainer : Control
{
    Card? currentCard = null;
    // On its card while TakesPresses
    CardInput? input;
    private SleeveInfo sleeveInfo = null!;
    private Orientation orientation = Orientation.VERTICAL;

    public Card? CurrentCard => currentCard;
    /// <summary>How its card is turned (see <see cref="ChangeOrientation"/>).</summary>
    public Orientation CardOrientation => orientation;
    public bool HasCard => currentCard is not null && currentCard.CurrentCard is not null;
    float FlipRotation => FlippedAppearance ? Mathf.Pi : 0;

    // The one size setting: the slot is a card at this scale (CardDefaultSize * CardScale),
    // whether or not it holds a card, so empty zones keep their place in the layout
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Render(); } } = SizeConstants.DefaultCardScale;

    /// <summary>Whether its card can be pressed (CardPressed, CardLongPressed); otherwise it only shows and presses go through it.</summary>
    public bool TakesPresses { get; set { field = value; Render(); } }

    /// <summary>With <see cref="TakesPresses"/>: whether its card can be dragged.</summary>
    public bool Draggable { get; set { field = value; Render(); } }

    /// <summary>With <see cref="TakesPresses"/>: whether a drag from its card aims (<see cref="CardAiming"/>) instead of moving it.</summary>
    public bool Aims { get; set { field = value; Render(); } }

    /// <summary>What a drag of its card picks up on its way; null for nothing.</summary>
    public CardGathering? Gathering { get; set { field = value; Render(); } }

    [Export]
    public bool FlippedAppearance { get; set { field = value; Render(); } } = false;

    // Stored in degrees so the getter matches what the setter receives;
    // otherwise every save/load cycle converts the value again
    [Export(PropertyHint.Range, "0, 359")]
    public float ContainerRotation { get; set { field = value; Render(); } } = 0;

    public override void _Ready()
    {
        ChildEnteredTree += OnChildEnteredTree;
        ChildExitingTree += OnChildExitedTree;

        if(GetChildCount() > 0 && GetChild(0) is Card card)
        {
            AdoptCard(card);
        }
        Render();
    }

    /// <summary>The card's size at this slot's scale, before any rotation.</summary>
    public Vector2 CardSize => SizeConstants.CardDefaultSize * CardScale;

    public void SetSleeveInfo(SleeveInfo sleeveInfo)
    {
        this.sleeveInfo = sleeveInfo;
        if(currentCard is not null)
        {
            currentCard.SleeveInfo = sleeveInfo;
        }
    }

    public void FaceUp()
    {
        if(currentCard is not null)
        {
            currentCard.IsFront = true;
        }
    }

    public void FaceDown()
    {
        if(currentCard is not null)
        {
            currentCard.IsFront = false;
        }
    }


    public void AddCard(Card card)
    {
        if(currentCard is not null)
        {
            RemoveCardAndFree();
        }
        orientation = Orientation.VERTICAL;

        // Setup happens in OnChildEnteredTree, the same as for cards added directly as children
        AddChild(card);
    }

    private void OnCardLongPressed(Card card)
    {
        CardLongPressed?.Invoke(card);
    }

    private void OnCardPressed(Card card)
    {
        CardPressed?.Invoke(card);
    }

    // The one place the container's properties are applied to its card,
    // used both when a card arrives and when a property changes
    private void Render()
    {
        CustomMinimumSize = CalculateSlotSize();
        if(CurrentCard is null) return;

        CurrentCard.Scale = new Vector2(CardScale, CardScale);
        CurrentCard.SleeveInfo = sleeveInfo;
        CurrentCard.Rotation = CalculateCardRotation(orientation);
        UpdateInput(CurrentCard);
    }

    private void UpdateInput(Card card)
    {
        if(Engine.IsEditorHint()) return;
        if(!TakesPresses)
        {
            RemoveInput();
            return;
        }
        if(input is null)
        {
            input = new CardInput(card);
            input.Pressed += OnCardPressed;
            input.LongPressed += OnCardLongPressed;
            input.DragStarted += OnCardDragging;
            input.Aiming += (aimed, step, pointer) => CardAiming?.Invoke(aimed, step, pointer);
        }
        input.Drags = Draggable;
        input.Aims = Aims;
        input.Gathering = Gathering;
    }

    private void RemoveInput()
    {
        input?.Remove();
        input = null;
    }

    private void OnCardDragging(Card card)
    {
        CardDragging?.Invoke(card);
    }

    public void RemoveCardAndFree()
    {
        currentCard?.QueueFree();
        RemoveCard();
    }

    public void RemoveCard()
    {
        if(currentCard is not null)
        {
            var card = currentCard;
            RemoveChild(card);
            ClearCardState(card);
        }
    }

    private void OnChildExitedTree(Node node)
    {
        // ChildExitingTree also fires when this container itself leaves the tree
        // (scene tab switch, reparent, close). Only drop the card when it is
        // really going away; explicit removals go through RemoveCard.
        if(node is Card card && card.IsQueuedForDeletion())
        {
            ClearCardState(card);
        }
    }

    private void ClearCardState(Card card)
    {
        if(!ReferenceEquals(currentCard, card)) return;

        currentCard = null;
        // A card being freed takes its input with it
        if(card.IsQueuedForDeletion()) input = null;
        else RemoveInput();
        card.Scale = Vector2.One;
    }

    private float CalculateCardRotation(Orientation orientation)
    {
        float orientationRotation = orientation switch
        {
            Orientation.VERTICAL => 0,
            Orientation.HORIZONTAL => Mathf.Pi /2,
            // Upside down (e.g. a Weiss Schwarz character that lost a battle)
            Orientation.REVERSE => Mathf.Pi,
            _ => throw new InvalidOperationException($"{GetPath()} can't show a card {orientation}")
        };

        return Mathf.DegToRad(ContainerRotation) + FlipRotation + orientationRotation;
    }

    private void OnChildEnteredTree(Node node)
    {
        if(node is not Card card) return;

        // Re-entering the tree with the same card (e.g. scene tab switch) keeps it as is
        if(ReferenceEquals(currentCard, card))
        {
            Render();
            return;
        }

        if(currentCard is not null)
        {
            RemoveCard();
        }

        AdoptCard(card);
    }

    private void AdoptCard(Card card)
    {
        currentCard = card;
        Render();
        CardAdded?.Invoke(card);
    }

    // The space the card takes as it's turned now (a sideways card is wider than tall)
    protected virtual Vector2 CalculateSlotSize()
    {
        var size = CardSize;
        var rotation = CalculateCardRotation(orientation);
        float cos = Mathf.Abs(Mathf.Cos(rotation));
        float sin = Mathf.Abs(Mathf.Sin(rotation));

        // Whole pixels, so lines of slots don't drift
        return new Vector2(
            Mathf.Round(size.X * cos + size.Y * sin),
            Mathf.Round(size.X * sin + size.Y * cos));
    }

    // Global transform of the card in this slot, or of where one would sit
    public Transform2D GetCardGlobalTransform()
    {
        if(CurrentCard is not null) return CurrentCard.GetGlobalTransform();
        return CardPlacement.Centered(this, CardScale, CalculateCardRotation(orientation));
    }

    public void ChangeOrientation(Orientation orientation)
    {
        this.orientation = orientation;
        Render();
    }

    public event Action<Card>? CardDragging;
    public event Action<Card, AimStep, Vector2>? CardAiming;
    public event Action<Card>? CardPressed;
    public event Action<Card>? CardLongPressed;
    public event Action<Card>? CardAdded;
}