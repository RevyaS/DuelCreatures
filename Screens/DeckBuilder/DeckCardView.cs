using System;
using ArC.CardGames.Components;
using Godot;

/// <summary>What <see cref="DeckCardView"/> shows about a card: <paramref name="LeadText"/> is the button that makes it lead the deck, null without one; <paramref name="HasPrevious"/> and <paramref name="HasNext"/> are whether another card is on that side.</summary>
public sealed record DeckCardInfo(CardBase Card, string Counts, bool CanAdd, bool CanRemove, string? LeadText, bool HasPrevious, bool HasNext);

/// <summary>
/// A card shown big with its details, and buttons to put copies in and take them out; swiping the card up and down does
/// what the buttons do. Tapping it shows its art alone (<see cref="CardArtView"/>); the arrows beside it go to the next and
/// previous card.
/// </summary>
public partial class DeckCardView : BigCardView
{
    Label Counts = null!;
    Button RemoveButton = null!, AddButton = null!, LeadButton = null!;
    TriangleButton PreviousButton = null!, NextButton = null!;
    CardArtView ArtView = null!;

    public event Action? Added, Removed, LeadPicked;

    public override void _Ready()
    {
        base._Ready();
        Counts = GetNode<Label>($"%{nameof(Counts)}");
        RemoveButton = GetNode<Button>($"%{nameof(RemoveButton)}");
        AddButton = GetNode<Button>($"%{nameof(AddButton)}");
        LeadButton = GetNode<Button>($"%{nameof(LeadButton)}");
        PreviousButton = GetNode<TriangleButton>($"%{nameof(PreviousButton)}");
        NextButton = GetNode<TriangleButton>($"%{nameof(NextButton)}");
        ArtView = GetNode<CardArtView>($"%{nameof(ArtView)}");

        PreviousButton.Pressed += () => Step(-1);
        NextButton.Pressed += () => Step(1);
        ArtView.Stepped += Step;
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
        if(ArtView.Visible) ShowArt();
    }

    /// <summary>Closes what's on top: the art alone, else the whole view.</summary>
    public void Close()
    {
        if(ArtView.Visible) ArtView.Hide();
        else Hide();
    }

    protected override void OnCardPressed() => ShowArt();

    private void ShowArt() => ArtView.Show(Card.Card, hasPrevious: !PreviousButton.Disabled, hasNext: !NextButton.Disabled);

    /// <summary>The same card, after the deck changed.</summary>
    public void Refresh(DeckCardInfo info)
    {
        Counts.Text = info.Counts;
        AddButton.Disabled = !info.CanAdd;
        RemoveButton.Disabled = !info.CanRemove;
        PreviousButton.Disabled = !info.HasPrevious;
        NextButton.Disabled = !info.HasNext;
        LeadButton.Visible = info.LeadText is not null;
        LeadButton.Text = info.LeadText ?? "";
    }
}
