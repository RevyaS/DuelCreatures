using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>A deck's overview: starter, clan, trigger counts and its cards per grade.</summary>
public partial class VanguardDeckList : VBoxContainer
{
    /// <summary>The starter's size, as a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float StarterScale { get; set { field = value; redraw?.Invoke(); } } = 0.35f;
    /// <summary>The other cards' size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; redraw?.Invoke(); } } = 0.28f;
    [Export(PropertyHint.Range, "1, 10, 1, or_greater")]
    public int CardsPerRow { get; set { field = value; redraw?.Invoke(); } } = 5;
    /// <summary>The counts' font size.</summary>
    [Export(PropertyHint.Range, "8, 100, 1, or_greater")]
    public int FontSize { get; set { field = value; redraw?.Invoke(); } } = 32;
    /// <summary>{0} triggers of the {1} a deck needs.</summary>
    [Export] public string TriggersText { get; set { field = value; redraw?.Invoke(); } } = "Triggers: {0}/{1}";
    /// <summary>{0} cards of the {1} a deck needs.</summary>
    [Export] public string TotalText { get; set { field = value; redraw?.Invoke(); } } = "Deck: {0}/{1}";
    /// <summary>A row's grade.</summary>
    [Export] public string GradeText { get; set { field = value; redraw?.Invoke(); } } = "Grade {0}";
    /// <summary>On a card: {0} is its copies.</summary>
    [Export] public string CopiesText { get; set { field = value; redraw?.Invoke(); } } = "x{0}";

    // Shows the same deck again, once it shows one
    Action? redraw;

    static readonly VanguardTrigger[] Triggers = [VanguardTrigger.CRITICAL, VanguardTrigger.DRAW, VanguardTrigger.HEAL, VanguardTrigger.STAND];

    Label DeckName = null!, ClanName = null!, TotalTriggers = null!, DeckTotal = null!, Problems = null!;
    Control StarterSlot = null!;
    Table TriggerTable = null!, CardsPerGrade = null!;
    Button BackButton = null!;

    public event Action? Closed;
    /// <summary>The id of the card pressed.</summary>
    public event Action<string>? CardPressed;

    public override void _Ready()
    {
        DeckName = GetNode<Label>($"%{nameof(DeckName)}");
        ClanName = GetNode<Label>($"%{nameof(ClanName)}");
        TotalTriggers = GetNode<Label>($"%{nameof(TotalTriggers)}");
        DeckTotal = GetNode<Label>($"%{nameof(DeckTotal)}");
        Problems = GetNode<Label>($"%{nameof(Problems)}");
        StarterSlot = GetNode<Control>($"%{nameof(StarterSlot)}");
        TriggerTable = GetNode<Table>($"%{nameof(TriggerTable)}");
        CardsPerGrade = GetNode<Table>($"%{nameof(CardsPerGrade)}");
        BackButton = GetNode<Button>($"%{nameof(BackButton)}");
        BackButton.Pressed += () => Closed?.Invoke();
    }

    public void ShowDeck(DeckInfo deck, CardCatalog catalog, IReadOnlyList<string> problems)
    {
        redraw = () => ShowDeck(deck, catalog, problems);
        var cards = deck.GetAllCards()
            .Where(card => catalog.Contains(card.Key))
            .Select(card => (Id: card.Key, Data: catalog.GetData(card.Key), Count: card.Value))
            .OrderBy(card => card.Data.Grade).ThenBy(card => card.Data.Name)
            .ToList();

        DeckName.Text = deck.Name;
        ClanName.Text = deck.Clan.DisplayName;

        StarterSlot.FreeChildren();
        if(deck.FirstVanguardId is not null && catalog.Contains(deck.FirstVanguardId))
        {
            StarterSlot.AddChild(CreateCard(deck.FirstVanguardId, catalog, StarterScale, ""));
        }

        TriggerTable.ClearRows();
        TriggerTable.AddRow(Triggers
            .Select(trigger => (Control)CreateLabel(cards.Where(card => card.Data.Trigger == trigger).Sum(card => card.Count).ToString()))
            .ToArray());
        int triggers = cards.Where(card => card.Data.Trigger != VanguardTrigger.NONE).Sum(card => card.Count);
        TotalTriggers.Text = string.Format(TriggersText, triggers, VanguardDeckRules.TriggerCount);
        DeckTotal.Text = string.Format(TotalText, cards.Sum(card => card.Count), VanguardDeckRules.DeckSize);

        CardsPerGrade.ClearRows();
        foreach(var grade in cards.GroupBy(card => card.Data.Grade))
        {
            var info = new VBoxContainer();
            info.AddChild(CreateLabel(string.Format(GradeText, grade.Key)));
            info.AddChild(CreateLabel(grade.Sum(card => card.Count).ToString()));

            var grid = new GridContainer { Columns = CardsPerRow };
            foreach(var card in grade)
            {
                grid.AddChild(CreateCard(card.Id, catalog, CardScale, string.Format(CopiesText, card.Count)));
            }
            CardsPerGrade.AddRow(info, grid);
        }

        Problems.Visible = problems.Count > 0;
        Problems.Text = string.Join("\n", problems);
    }

    private TappableCard CreateCard(string cardId, CardCatalog catalog, float scale, string badge)
    {
        var view = TappableCard.CreateBadged(catalog.Create(cardId), scale);
        view.BadgeText = badge;
        view.Pressed += () => CardPressed?.Invoke(cardId);
        return view;
    }

    private Label CreateLabel(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        return label;
    }
}
