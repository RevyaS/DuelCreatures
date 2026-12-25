using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using static SceneHelper;

/// <summary>One of the decks in a <see cref="DeckOverview"/>, e.g. the Extra Deck; <paramref name="Kinds"/> counts its kinds of cards.</summary>
public sealed record OverviewSection(string Title, string Kinds, IReadOnlyList<StripCard> Cards);

/// <summary>
/// The whole deck at once: the card that leads it beside its name and what keeps it from being played, then each of its decks
/// with the cards in order. Tap a card for its details.
/// </summary>
public partial class DeckOverview : Control
{
    const string CardScene = "res://Screens/DeckBuilder/DeckCard.tscn";

    /// <summary>The cards' size, as a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")] public float CardScale { get; set; } = 0.27f;
    [Export] public int Separation { get; set; } = 12;
    /// <summary>The size of the card that leads, at the top.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")] public float LeadCardScale { get; set; } = 0.33f;
    [Export] public Color LeadOutline { get; set; } = new(1f, 0.8f, 0.2f);
    [Export] public int FontSize { get; set; } = 36;
    [Export] public int KindsFontSize { get; set; } = 28;
    [Export] public Color KindsColor { get; set; } = new(0.75f, 0.75f, 0.75f);
    [Export] public string ReadyText { get; set; } = "Ready to play";

    Label Title = null!, Problems = null!, Ready = null!;
    VBoxContainer Groups = null!;
    Control LeadSlot = null!;
    Button CloseButton = null!;

    /// <summary>The id of the card pressed.</summary>
    public event Action<string>? CardPressed;

    public override void _Ready()
    {
        Title = GetNode<Label>($"%{nameof(Title)}");
        Ready = GetNode<Label>($"%{nameof(Ready)}");
        Problems = GetNode<Label>($"%{nameof(Problems)}");
        LeadSlot = GetNode<Control>($"%{nameof(LeadSlot)}");
        Groups = GetNode<VBoxContainer>($"%{nameof(Groups)}");
        CloseButton = GetNode<Button>($"%{nameof(CloseButton)}");
        CloseButton.Pressed += Hide;
    }

    /// <summary>Shows a deck; <paramref name="lead"/> is null without a card that leads it.</summary>
    public void Show(string title, StripCard? lead, IReadOnlyList<string> problems, IEnumerable<OverviewSection> sections)
    {
        Title.Text = title;
        Ready.Text = ReadyText;
        Ready.Visible = problems.Count == 0;
        Problems.Visible = problems.Count > 0;
        Problems.Text = string.Join("\n", problems);

        LeadSlot.FreeChildren();
        LeadSlot.Visible = lead is not null;
        if(lead is not null)
        {
            var card = Create(lead, LeadCardScale);
            card.Outline = LeadOutline;
            LeadSlot.AddChild(card);
        }

        Groups.FreeChildren();
        foreach(var section in sections)
        {
            Groups.AddChild(new HSeparator());
            Groups.AddChild(CreateLabel(section.Title, FontSize));
            if(section.Kinds.Length > 0)
            {
                var kinds = CreateLabel(section.Kinds, KindsFontSize);
                kinds.Modulate = KindsColor;
                kinds.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                Groups.AddChild(kinds);
            }

            var cards = new HFlowContainer();
            cards.AddThemeConstantOverride("h_separation", Separation);
            cards.AddThemeConstantOverride("v_separation", Separation);
            foreach(var card in section.Cards) cards.AddChild(Create(card, CardScale));
            Groups.AddChild(cards);
        }
        Show();
    }

    private static Label CreateLabel(string text, int fontSize)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }

    private TappableCard Create(StripCard card, float scale)
    {
        var node = GetScene<TappableCard>(CardScene);
        node.CardScale = scale;
        // This list scrolls up and down
        node.Gestures.Swipes = false;
        node.Show(card.Card);
        node.BadgeText = card.Badge;
        node.Pressed += () => CardPressed?.Invoke(card.Id);
        return node;
    }
}
