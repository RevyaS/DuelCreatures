using System;
using Godot;

/// <summary>
/// Lets a card be pressed, held and dragged. A card alone is only its looks and lets every press through; whoever wants
/// presses on it puts one of these on it (CardContainer.TakesPresses does, for the card it holds).
/// </summary>
public sealed class CardInput
{
    readonly Card card;
    // A child of the card, so it follows the card's place, size and turn
    readonly GestureDetector gestures;

    public event Action<Card>? Pressed;
    public event Action<Card>? LongPressed;
    /// <summary>A drag of the card starts (CardDrag carries it from here).</summary>
    public event Action<Card>? DragStarted;

    public CardInput(Card card)
    {
        this.card = card;
        // A card dragged out of a list drags in any direction instead of scrolling it
        gestures = new GestureDetector { Name = "CardInput", ScrollsParent = false };
        gestures.Tapped += () => Pressed?.Invoke(card);
        gestures.LongPressed += () => LongPressed?.Invoke(card);
        gestures.DragStarted += _ => DragStarted?.Invoke(card);
        CardDrag.Follow(gestures, () => card);
        card.AddChild(gestures);
        card.MouseFilter = Control.MouseFilterEnum.Stop;
    }

    /// <summary>Whether the card can be dragged.</summary>
    public bool Drags
    {
        get => gestures.Drags;
        set => gestures.Drags = value;
    }

    /// <summary>The card is only its looks again.</summary>
    public void Remove()
    {
        card.MouseFilter = Control.MouseFilterEnum.Ignore;
        card.RemoveChild(gestures);
        gestures.QueueFree();
    }
}
