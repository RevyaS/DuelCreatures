using System;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// A card's art alone, as big as the screen lets it. The sides and a swipe sideways go to the next or previous card
/// (<see cref="Stepped"/>); a tap anywhere else closes it.
/// </summary>
public partial class CardArtView : Control
{
    TappableCard Art = null!;
    TriangleButton PreviousButton = null!, NextButton = null!;

    /// <summary>1 for the next card, -1 for the previous.</summary>
    public event Action<int>? Stepped;

    public override void _Ready()
    {
        Art = GetNode<TappableCard>($"%{nameof(Art)}");
        PreviousButton = GetNode<TriangleButton>($"%{nameof(PreviousButton)}");
        NextButton = GetNode<TriangleButton>($"%{nameof(NextButton)}");

        GetNode<GestureDetector>("%Background").Tapped += Hide;
        Art.Pressed += Hide;
        Art.Gestures.Swiped += direction =>
        {
            if(direction == GestureDetector.SwipeDirection.Left) Stepped?.Invoke(1);
            else if(direction == GestureDetector.SwipeDirection.Right) Stepped?.Invoke(-1);
        };
        PreviousButton.Pressed += () => Stepped?.Invoke(-1);
        NextButton.Pressed += () => Stepped?.Invoke(1);
    }

    public void Show(CardBase card, bool hasPrevious, bool hasNext)
    {
        Art.Show(card);
        PreviousButton.Disabled = !hasPrevious;
        NextButton.Disabled = !hasNext;
        Show();
    }
}
