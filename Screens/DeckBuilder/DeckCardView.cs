using System;
using ArC.CardGames.Components;
using Godot;

/// <summary>What <see cref="DeckCardView"/> shows about a card: <paramref name="LeadText"/> is the button that makes it lead the deck, null without one.</summary>
public sealed record DeckCardInfo(CardBase Card, string Counts, bool CanAdd, bool CanRemove, string? LeadText);

/// <summary>
/// A card shown big with its details, and buttons to put copies in and take them out; swiping the card up and down does
/// what the buttons do.
/// </summary>
public partial class DeckCardView : BigCardView
{
    Label Counts = null!;
    Button RemoveButton = null!, AddButton = null!, LeadButton = null!;

    public event Action? Added, Removed, LeadPicked;

    public override void _Ready()
    {
        base._Ready();
        Counts = GetNode<Label>($"%{nameof(Counts)}");
        RemoveButton = GetNode<Button>($"%{nameof(RemoveButton)}");
        AddButton = GetNode<Button>($"%{nameof(AddButton)}");
        LeadButton = GetNode<Button>($"%{nameof(LeadButton)}");

        AddButton.Pressed += () => Added?.Invoke();
        RemoveButton.Pressed += () => Removed?.Invoke();
        LeadButton.Pressed += () => LeadPicked?.Invoke();
        Card.SwipedUp += () => Added?.Invoke();
        Card.SwipedDown += () => Removed?.Invoke();
    }

    public void Show(DeckCardInfo info)
    {
        Refresh(info);
        Show(info.Card);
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
