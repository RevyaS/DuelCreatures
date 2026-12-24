using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Edits one deck of the current profile. Pool cards: swipe up adds a copy, swipe down removes one, long press sets a grade 0 as the starter.
/// Deck cards: swipe down removes a copy, long press sets it as the starter. Pressing any card shows its info.
/// </summary>
public partial class VanguardDeckBuilderScreen : Control
{
    /// <summary>The pool's cards' size, as a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float PoolCardScale { get; set { field = value; if(IsNodeReady()) RenderPool(); } } = 0.35f;
    /// <summary>The size of the deck's cards and its starter.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float DeckCardScale { get; set { field = value; if(IsNodeReady()) RenderDeck(); } } = 0.35f;
    [Export] public Color StarterOutline { get; set { field = value; if(IsNodeReady()) RenderDeck(); } } = new(1f, 0.8f, 0.2f);
    /// <summary>In the starter's place while the deck has none.</summary>
    [Export(PropertyHint.MultilineText)]
    public string NoStarterText { get; set { field = value; if(IsNodeReady()) RenderDeck(); } } = "Long press\na grade 0";
    /// <summary>On a card of the deck: {0} is its copies.</summary>
    [Export] public string CopiesText { get; set { field = value; if(IsNodeReady()) RenderDeck(); } } = "x{0}";
    /// <summary>On a card of the pool: {0} copies are in the deck, {1} are owned.</summary>
    [Export] public string InDeckText { get; set { field = value; if(IsNodeReady()) RenderPool(); } } = "{0}/{1}";
    /// <summary>The deck's size: {0} cards of {1}.</summary>
    [Export] public string TotalText { get; set { field = value; if(IsNodeReady()) RenderHeader(); } } = "{0}/{1}";
    [Export] public string SavedText { get; set; } = "Saved";
    /// <summary>Saved, but the deck can't be played: {0} is the first problem.</summary>
    [Export] public string SavedUnplayableText { get; set; } = "Saved, not playable yet: {0}";
    /// <summary>Added when it has more problems: {0} is how many.</summary>
    [Export] public string MoreProblemsText { get; set; } = " (+{0} more)";

    DataManager DataManager = null!;
    CardCatalog Catalog = null!;
    IReadOnlyDictionary<string, int> OwnedCards = null!;
    DeckInfo opened = null!;
    VanguardDeckEditor Editor = null!;
    DeckInfo Deck => Editor.Deck;
    int? DeckIndex;

    bool ownedOnly = true;
    int? gradeFilter;
    string search = string.Empty;

    Label DeckName = null!, G1Count = null!, G2Count = null!, G3Count = null!, TriggerCount = null!, TotalCount = null!, StatusLabel = null!;
    Button RenameButton = null!, OwnedButton = null!, AllButton = null!, ConfirmDeckButton = null!;
    Button SearchButton = null!, ResetButton = null!, AllGrades = null!, BackButton = null!, SaveButton = null!;
    LineEdit SearchBar = null!;
    ConfirmationDialog RenameDialog = null!;
    LineEdit NameEdit = null!;
    ConfirmationDialog UnsavedDialog = null!;
    Control StarterSlot = null!, DeckCards = null!, CardPoolList = null!;
    Control CardInfoOverlay = null!, DeckListOverlay = null!;
    VanguardCardInfo CardInfo = null!;
    VanguardDeckList DeckList = null!;

    /// <summary>Call before adding the screen to the tree. A null index makes a new deck in the profile on save.</summary>
    public void Initialize(DeckInfo deck, int? deckIndex)
    {
        opened = deck.Clone();
        DeckIndex = deckIndex;
    }

    public override void _Ready()
    {
        DataManager = DataManager.Get(this);
        Catalog = DataManager.CardPools.Cards;
        OwnedCards = DataManager.Profiles.Current?.OwnedCards ?? throw new InvalidOperationException("The deck builder needs a loaded profile");
        Editor = new(opened, Catalog, OwnedCards);

        DeckName = GetNode<Label>($"%{nameof(DeckName)}");
        G1Count = GetNode<Label>($"%{nameof(G1Count)}");
        G2Count = GetNode<Label>($"%{nameof(G2Count)}");
        G3Count = GetNode<Label>($"%{nameof(G3Count)}");
        TriggerCount = GetNode<Label>($"%{nameof(TriggerCount)}");
        TotalCount = GetNode<Label>($"%{nameof(TotalCount)}");
        StatusLabel = GetNode<Label>($"%{nameof(StatusLabel)}");
        StarterSlot = GetNode<Control>($"%{nameof(StarterSlot)}");
        DeckCards = GetNode<Control>($"%{nameof(DeckCards)}");
        CardPoolList = GetNode<Control>($"%{nameof(CardPoolList)}");
        SearchBar = GetNode<LineEdit>($"%{nameof(SearchBar)}");
        CardInfoOverlay = GetNode<Control>($"%{nameof(CardInfoOverlay)}");
        DeckListOverlay = GetNode<Control>($"%{nameof(DeckListOverlay)}");
        CardInfo = GetNode<VanguardCardInfo>($"%{nameof(CardInfo)}");
        DeckList = GetNode<VanguardDeckList>($"%{nameof(DeckList)}");

        RenameDialog = GetNode<ConfirmationDialog>($"%{nameof(RenameDialog)}");
        NameEdit = GetNode<LineEdit>($"%{nameof(NameEdit)}");
        RenameDialog.RegisterTextEnter(NameEdit);
        RenameDialog.Confirmed += RenameDeck;
        UnsavedDialog = GetNode<ConfirmationDialog>($"%{nameof(UnsavedDialog)}");
        UnsavedDialog.Confirmed += () => GUIManager.Get(this).OpenMainScreen();

        RenameButton = GetNode<Button>($"%{nameof(RenameButton)}");
        RenameButton.Pressed += ShowRenameDialog;
        ConfirmDeckButton = GetNode<Button>($"%{nameof(ConfirmDeckButton)}");
        ConfirmDeckButton.Pressed += ShowDeckList;
        SearchButton = GetNode<Button>($"%{nameof(SearchButton)}");
        SearchButton.Pressed += ToggleSearch;
        ResetButton = GetNode<Button>($"%{nameof(ResetButton)}");
        ResetButton.Pressed += ResetFilters;
        BackButton = GetNode<Button>($"%{nameof(BackButton)}");
        BackButton.Pressed += BackPressed;
        SaveButton = GetNode<Button>($"%{nameof(SaveButton)}");
        SaveButton.Pressed += SaveDeck;
        SearchBar.TextChanged += text =>
        {
            search = text;
            RenderPool();
        };

        OwnedButton = GetNode<Button>($"%{nameof(OwnedButton)}");
        AllButton = GetNode<Button>($"%{nameof(AllButton)}");
        var ownershipGroup = new ButtonGroup();
        ownershipGroup.Pressed += button =>
        {
            ownedOnly = button == OwnedButton;
            RenderPool();
        };
        SetButtonGroup(ownershipGroup, OwnedButton, AllButton);
        OwnedButton.ButtonPressed = true;

        AllGrades = GetNode<Button>($"%{nameof(AllGrades)}");
        var gradeGroup = new ButtonGroup();
        var gradeButtons = Enumerable.Range(0, 5).Select(grade => GetNode<Button>($"%Grade{grade}")).ToArray();
        SetButtonGroup(gradeGroup, [AllGrades, ..gradeButtons]);
        gradeGroup.Pressed += button =>
        {
            gradeFilter = button == AllGrades ? null : Array.IndexOf(gradeButtons, button);
            RenderPool();
        };
        AllGrades.ButtonPressed = true;

        CardInfo.Closed += () => CardInfoOverlay.Hide();
        DeckList.Closed += () => DeckListOverlay.Hide();
        DeckList.CardPressed += ShowCardInfo;

        Render();
    }

    #region Deck changes
    // Says what the edit did, and shows the deck when it changed
    private void Show(DeckEdit? edit)
    {
        if(edit is not { } done) return;
        SetStatus(done.Message);
        if(done.Changed) Render();
    }

    private void SaveDeck()
    {
        DeckIndex = DataManager.Decks.Save(Deck.Clone(), DeckIndex);
        Editor.MarkSaved();

        var problems = DataManager.Decks.Validate(Deck);
        SetStatus(problems.Count == 0
            ? SavedText
            : string.Format(SavedUnplayableText, problems[0]) + (problems.Count > 1 ? string.Format(MoreProblemsText, problems.Count - 1) : string.Empty));
    }
    #endregion

    #region Rendering
    private void Render()
    {
        RenderHeader();
        RenderDeck();
        RenderPool();
    }

    private void RenderHeader()
    {
        var cards = Deck.GetAllCards().Select(card => (Data: Catalog.GetData(card.Key), Count: card.Value)).ToList();
        int CountGrade(int grade) => cards.Where(card => card.Data.Grade == grade).Sum(card => card.Count);

        DeckName.Text = Deck.Name;
        G1Count.Text = CountGrade(1).ToString();
        G2Count.Text = CountGrade(2).ToString();
        G3Count.Text = CountGrade(3).ToString();
        TriggerCount.Text = cards.Where(card => card.Data.Trigger != VanguardTrigger.NONE).Sum(card => card.Count).ToString();
        TotalCount.Text = string.Format(TotalText, cards.Sum(card => card.Count), VanguardDeckRules.DeckSize);
    }

    private void RenderDeck()
    {
        StarterSlot.FreeChildren();
        if(Deck.FirstVanguardId is { } starterId)
        {
            var starter = CreateCard(starterId, DeckCardScale);
            starter.Outline = StarterOutline;
            starter.SwipedDown += () => Show(Editor.RemoveStarter());
            StarterSlot.AddChild(starter);
        }
        else
        {
            StarterSlot.AddChild(new Label
            {
                Text = NoStarterText,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });
        }

        DeckCards.FreeChildren();
        foreach(var (cardId, count) in SortById(Deck.Cards))
        {
            var view = CreateCard(cardId, DeckCardScale);
            view.BadgeText = string.Format(CopiesText, count);
            view.SwipedDown += () => Show(Editor.Remove(cardId));
            view.LongPressed += () => Show(Editor.SetStarter(cardId));
            DeckCards.AddChild(view);
        }
    }

    private void RenderPool()
    {
        CardPoolList.FreeChildren();
        var cards = Catalog.GetCards(Deck.Clan)
            .Where(card => !ownedOnly || OwnedCards.GetValueOrDefault(card.Id) > 0)
            .Where(card => gradeFilter is null || card.Grade == gradeFilter)
            .Where(card => search.Length == 0 || card.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(card => card.Grade).ThenBy(card => card.Name);

        foreach(var card in cards)
        {
            int owned = OwnedCards.GetValueOrDefault(card.Id);
            int inDeck = Deck.GetCount(card.Id);

            var view = CreateCard(card.Id, PoolCardScale);
            view.BadgeText = string.Format(InDeckText, inDeck, owned);
            view.Dimmed = !Editor.CanAdd(card.Id);
            view.SwipedUp += () => Show(Editor.Add(card.Id));
            view.SwipedDown += () => Show(Editor.Remove(card.Id));
            view.LongPressed += () => Show(Editor.SetStarter(card.Id));
            CardPoolList.AddChild(view);
        }
    }

    private TappableCard CreateCard(string cardId, float scale)
    {
        var view = TappableCard.CreateBadged(Catalog.Create(cardId), scale);
        view.Pressed += () => ShowCardInfo(cardId);
        return view;
    }

    private IEnumerable<KeyValuePair<string, int>> SortById(Dictionary<string, int> cards) => cards
        .OrderBy(card => Catalog.GetData(card.Key).Grade)
        .ThenBy(card => Catalog.GetData(card.Key).Name);

    private void SetStatus(string status) => StatusLabel.Text = status;
    #endregion

    #region Overlays and dialogs
    private void ShowCardInfo(string cardId)
    {
        CardInfo.ShowCard(Catalog.Create(cardId), OwnedCards.GetValueOrDefault(cardId), Deck.GetCount(cardId));
        CardInfoOverlay.Show();
    }

    private void ShowDeckList()
    {
        DeckList.ShowDeck(Deck, Catalog, DataManager.Decks.Validate(Deck));
        DeckListOverlay.Show();
    }

    private void ToggleSearch()
    {
        SearchBar.Visible = !SearchBar.Visible;
        if(SearchBar.Visible) SearchBar.GrabFocus();
    }

    private void ResetFilters()
    {
        SearchBar.Text = string.Empty;
        SearchBar.Hide();
        search = string.Empty;
        AllGrades.ButtonPressed = true;
        gradeFilter = null;
        RenderPool();
    }

    private void ShowRenameDialog()
    {
        NameEdit.Text = Deck.Name;
        RenameDialog.PopupCentered();
        NameEdit.GrabFocus();
        NameEdit.SelectAll();
    }

    private void RenameDeck() => Show(Editor.Rename(NameEdit.Text));

    private void BackPressed()
    {
        var guiManager = GUIManager.Get(this);
        if(!Editor.Dirty)
        {
            guiManager.OpenMainScreen();
            return;
        }

        UnsavedDialog.PopupCentered();
    }
    #endregion

    private static void SetButtonGroup(ButtonGroup group, params Button[] buttons)
    {
        foreach(var button in buttons)
        {
            button.ToggleMode = true;
            button.ButtonGroup = group;
        }
    }
}
