using System;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// One card of any game shown big over the screen, with its game's details under it. On the card: swipe sideways for the
/// next or previous one (<see cref="Stepped"/>), tap to close (or what
/// a subclass does instead). A subclass adds what its screen shows about the card.
/// </summary>
public partial class BigCardView : Control
{
    protected TappableCard Card { get; private set; } = null!;
    Control DetailsSlot = null!;
    CardDetailsView details = null!;

    /// <summary>1 for the next card, -1 for the previous.</summary>
    public event Action<int>? Stepped;

    public override void _Ready()
    {
        Card = GetNode<TappableCard>($"%{nameof(Card)}");
        DetailsSlot = GetNode<Control>($"%{nameof(DetailsSlot)}");
        GetNode<Button>("%CloseButton").Pressed += Hide;
        Card.Pressed += OnCardPressed;
        Card.Gestures.Swiped += direction =>
        {
            if(direction == GestureDetector.SwipeDirection.Left) Step(1);
            else if(direction == GestureDetector.SwipeDirection.Right) Step(-1);
        };
    }

    /// <summary>Shows cards with the details of the game <paramref name="style"/> is of. Nothing here provides an activation gate, so their skills read as text.</summary>
    public void Use(CardGameStyle style)
    {
        var scene = style.CardDetailsScene ?? throw new InvalidOperationException($"{style.ResourcePath} has no {nameof(style.CardDetailsScene)}");
        DetailsSlot.FreeChildren();
        details = scene.Instantiate<CardDetailsView>();
        DetailsSlot.AddChild(details);
    }

    protected virtual void OnCardPressed() => Hide();

    protected void Step(int step) => Stepped?.Invoke(step);

    protected void Show(CardBase card)
    {
        Card.Show(card);
        details.Show(new CardDetail(card));
        Show();
    }
}
