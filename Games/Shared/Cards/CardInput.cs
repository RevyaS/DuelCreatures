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
    /// <summary>A drag from the card while it <see cref="Aims"/>, at the global pointer position.</summary>
    public event Action<Card, AimStep, Vector2>? Aiming;

    public CardInput(Card card)
    {
        this.card = card;
        // A card dragged out of a list drags in any direction instead of scrolling it
        gestures = new GestureDetector { Name = "CardInput", ScrollsParent = false };
        gestures.Tapped += () => Pressed?.Invoke(card);
        gestures.LongPressed += () => LongPressed?.Invoke(card);
        gestures.DragStarted += position =>
        {
            if(Aims) Aim(AimStep.Start, position);
            else DragStarted?.Invoke(card);
        };
        gestures.DragMoved += position => Aim(AimStep.Move, position);
        gestures.DragEnded += position => Aim(AimStep.End, position);
        gestures.DragCancelled += () => Aim(AimStep.Cancel, Vector2.Zero);
        CardDrag.Follow(gestures, () => Aims ? null : card, () => Gathering);
        card.AddChild(gestures);
        card.MouseFilter = Control.MouseFilterEnum.Stop;
    }

    private void Aim(AimStep step, Vector2 pointer)
    {
        if(Aims) Aiming?.Invoke(card, step, pointer);
    }

    /// <summary>Whether the card can be dragged.</summary>
    public bool Drags { get; set { field = value; gestures.Drags = Drags || Aims; } }

    /// <summary>A drag from the card aims (<see cref="Aiming"/>) and leaves the card where it is, instead of moving it out.</summary>
    public bool Aims { get; set { field = value; gestures.Drags = Drags || Aims; } }

    /// <summary>What a drag of the card picks up on its way; null for nothing.</summary>
    public CardGathering? Gathering { get; set; }

    /// <summary>The card is only its looks again.</summary>
    public void Remove()
    {
        card.MouseFilter = Control.MouseFilterEnum.Ignore;
        card.RemoveChild(gestures);
        gestures.QueueFree();
    }
}
