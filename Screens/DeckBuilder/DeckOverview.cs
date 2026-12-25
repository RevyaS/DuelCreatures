using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using static SceneHelper;

/// <summary>The cards of one category in a <see cref="DeckOverview"/>.</summary>
public sealed record OverviewGroup(string Title, IReadOnlyList<StripCard> Cards);

/// <summary>The whole deck at once: what keeps it from being played, and its cards by category. Tap a card for its details.</summary>
public partial class DeckOverview : Control
{
    const string CardScene = "res://Screens/DeckBuilder/DeckCard.tscn";

    /// <summary>The cards' size, as a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")] public float CardScale { get; set; } = 0.27f;
    [Export] public int Separation { get; set; } = 12;
    [Export] public int FontSize { get; set; } = 36;
    [Export] public string ReadyText { get; set; } = "Ready to play";

    Label Title = null!, Problems = null!, Ready = null!;
    VBoxContainer Groups = null!;
    Button CloseButton = null!;

    /// <summary>The id of the card pressed.</summary>
    public event Action<string>? CardPressed;

    public override void _Ready()
    {
        Title = GetNode<Label>($"%{nameof(Title)}");
        Ready = GetNode<Label>($"%{nameof(Ready)}");
        Problems = GetNode<Label>($"%{nameof(Problems)}");
        Groups = GetNode<VBoxContainer>($"%{nameof(Groups)}");
        CloseButton = GetNode<Button>($"%{nameof(CloseButton)}");
        CloseButton.Pressed += Hide;
    }

    public void Show(string title, IReadOnlyList<string> problems, IEnumerable<OverviewGroup> groups)
    {
        Title.Text = title;
        Ready.Text = ReadyText;
        Ready.Visible = problems.Count == 0;
        Problems.Visible = problems.Count > 0;
        Problems.Text = string.Join("\n", problems);

        Groups.FreeChildren();
        foreach(var group in groups)
        {
            var heading = new Label { Text = group.Title };
            heading.AddThemeFontSizeOverride("font_size", FontSize);
            Groups.AddChild(heading);

            var cards = new HFlowContainer();
            cards.AddThemeConstantOverride("h_separation", Separation);
            cards.AddThemeConstantOverride("v_separation", Separation);
            foreach(var card in group.Cards) cards.AddChild(Create(card));
            Groups.AddChild(cards);
        }
        Show();
    }

    private TappableCard Create(StripCard card)
    {
        var node = GetScene<TappableCard>(CardScene);
        node.CardScale = CardScale;
        // This list scrolls up and down
        node.Gestures.Swipes = false;
        node.Show(card.Card);
        node.BadgeText = card.Badge;
        node.Pressed += () => CardPressed?.Invoke(card.Id);
        return node;
    }
}
