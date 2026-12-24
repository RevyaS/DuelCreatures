using System;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>A card shown big, with how many copies are owned and in the deck, and its details.</summary>
public partial class VanguardCardInfo : VBoxContainer
{
    /// <summary>The card's size, as a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; if(shown is not null) shown.CardScale = value; } } = 1.4f;
    /// <summary>{0} copies are owned, {1} are in the deck.</summary>
    [Export] public string OwnedText { get; set; } = "Owned:{0}      In Deck:{1}";

    TappableCard? shown;

    Label Owned = null!;
    Control CardSlot = null!;
    CardDetailsView CardDetails = null!;
    Button BackButton = null!;

    public event Action? Closed;

    public override void _Ready()
    {
        Owned = GetNode<Label>($"%{nameof(Owned)}");
        CardSlot = GetNode<Control>($"%{nameof(CardSlot)}");
        // Nothing here provides an activation gate, so its skills show as disabled buttons: read-only
        CardDetails = GetNode<CardDetailsView>($"%{nameof(CardDetails)}");
        BackButton = GetNode<Button>($"%{nameof(BackButton)}");
        BackButton.Pressed += () => Closed?.Invoke();
    }

    public void ShowCard(VanguardCard card, int owned, int inDeck)
    {
        CardSlot.FreeChildren();
        shown = TappableCard.CreateBadged(card, CardScale);
        CardSlot.AddChild(shown);

        Owned.Text = string.Format(OwnedText, owned, inDeck);
        CardDetails.Show(new CardDetail(card));
    }
}
