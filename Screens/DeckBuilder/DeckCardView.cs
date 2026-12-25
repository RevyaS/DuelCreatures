using System;
using ArC.CardGames.Components;
using Godot;

/// <summary>What <see cref="DeckCardView"/> shows about a card: <paramref name="LeadText"/> is the button that makes it lead the deck, null without one.</summary>
public sealed record DeckCardInfo(CardBase Card, string Counts, bool CanAdd, bool CanRemove, string? LeadText);

/// <summary>
/// A card shown big with its details, and buttons to put copies in and take them out. On the card: swipe sideways for the
/// next or previous card, up and down like the buttons, tap to close.
/// </summary>
public partial class DeckCardView : Control
{
    TappableCard Card = null!;
    Label Counts = null!;
    Control DetailsSlot = null!;
    Button RemoveButton = null!, AddButton = null!, LeadButton = null!, CloseButton = null!;
    CardDetailsView details = null!;

    public event Action? Added, Removed, LeadPicked;
    /// <summary>1 for the next card, -1 for the previous.</summary>
    public event Action<int>? Stepped;

    public override void _Ready()
    {
        Card = GetNode<TappableCard>($"%{nameof(Card)}");
        Counts = GetNode<Label>($"%{nameof(Counts)}");
        DetailsSlot = GetNode<Control>($"%{nameof(DetailsSlot)}");
        RemoveButton = GetNode<Button>($"%{nameof(RemoveButton)}");
        AddButton = GetNode<Button>($"%{nameof(AddButton)}");
        LeadButton = GetNode<Button>($"%{nameof(LeadButton)}");
        CloseButton = GetNode<Button>($"%{nameof(CloseButton)}");

        AddButton.Pressed += () => Added?.Invoke();
        RemoveButton.Pressed += () => Removed?.Invoke();
        LeadButton.Pressed += () => LeadPicked?.Invoke();
        CloseButton.Pressed += Hide;
        Card.Pressed += Hide;
        Card.SwipedUp += () => Added?.Invoke();
        Card.SwipedDown += () => Removed?.Invoke();
        Card.Gestures.Swiped += direction =>
        {
            if(direction == GestureDetector.SwipeDirection.Left) Stepped?.Invoke(1);
            else if(direction == GestureDetector.SwipeDirection.Right) Stepped?.Invoke(-1);
        };
    }

    /// <summary>The game's card details, shown under the card. Nothing here provides an activation gate, so its skills read as text.</summary>
    public void Use(PackedScene detailsScene)
    {
        details = detailsScene.Instantiate<CardDetailsView>();
        DetailsSlot.AddChild(details);
    }

    public void Show(DeckCardInfo info)
    {
        Card.Show(info.Card);
        details.Show(new CardDetail(info.Card));
        Refresh(info);
        Show();
    }

    /// <summary>The same card, after the deck changed.</summary>
    public void Refresh(DeckCardInfo info)
    {
        Counts.Text = info.Counts;
        AddButton.Disabled = !info.CanAdd;
        RemoveButton.Disabled = !info.CanRemove;
        LeadButton.Visible = info.LeadText is not null;
        LeadButton.Text = info.LeadText ?? "";
    }
}
