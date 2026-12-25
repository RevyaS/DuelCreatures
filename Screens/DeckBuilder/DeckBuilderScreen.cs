using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using Godot;
using static SceneHelper;

/// <summary>
/// Edits one deck of the current profile, of any game (<see cref="DeckGame"/>). The deck is on top, the cards to pick from
/// under it, both scrolled sideways: swipe a card up to put a copy in, down to take one out, hold it to put in all that fit,
/// tap it for its details. The chips count the deck's kinds of cards and show only that kind.
/// </summary>
public partial class DeckBuilderScreen : Control
{
    const string LeadCardScene = "res://Screens/DeckBuilder/DeckCard.tscn";

    /// <summary>The size of the card that leads (the starter, the Oshi), as a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")] public float LeadCardScale { get; set; } = 0.38f;
    [Export] public Color LeadOutline { get; set; } = new(1f, 0.8f, 0.2f);
    [Export] public int ChipFontSize { get; set; } = 34;
    [Export] public Vector2 ChipSize { get; set; } = new(110, 90);
    [Export] public Color ProblemColor { get; set; } = new(1f, 0.55f, 0.45f);
    [Export] public Color ReadyColor { get; set; } = new(0.55f, 0.9f, 0.55f);

    [ExportGroup("Texts")]
    /// <summary>On a card of the deck: {0} is its copies.</summary>
    [Export] public string CopiesText { get; set; } = "x{0}";
    /// <summary>On a card to pick from: {0} copies are in the deck, {1} may be.</summary>
    [Export] public string InDeckText { get; set; } = "{0}/{1}";
    /// <summary>A section's size: {0} its name, {1} its cards, {2} how many it needs.</summary>
    [Export] public string SectionText { get; set; } = "{0} {1}/{2}";
    [Export] public string AllText { get; set; } = "All";
    /// <summary>A chip: {0} the kind, {1} how many are in the deck.</summary>
    [Export] public string ChipText { get; set; } = " {0}  {1} ";
    /// <summary>A chip of a kind with a limit: {2} is the limit.</summary>
    [Export] public string LimitedChipText { get; set; } = " {0}  {1}/{2} ";
    /// <summary>In the leading card's empty place: {0} is what it's called.</summary>
    [Export(PropertyHint.MultilineText)] public string PickLeadText { get; set; } = "Tap to pick\nthe {0}";
    [Export] public string PickingLeadText { get; set; } = "Swipe a card up to make it the {0}";
    [Export] public string MakeLeadText { get; set; } = "Make it the {0}";
    [Export] public string DetailCountsText { get; set; } = "In deck: {0}";
    [Export] public string DetailOwnedText { get; set; } = "In deck: {0}    Owned: {1}";
    [Export] public string OwnedOnlyText { get; set; } = "Owned";
    [Export] public string AllCardsText { get; set; } = "All cards";
    [Export] public string ReadyText { get; set; } = "Ready";
    /// <summary>{0} things keep the deck from being played.</summary>
    [Export] public string ProblemsText { get; set; } = "{0} to fix";
    [Export] public string HintText { get; set; } = "Swipe up to add, down to remove. Hold to add all";
    [Export] public string SavedText { get; set; } = "Saved";
    [Export] public string SavedUnplayableText { get; set; } = "Saved, not playable yet";
    [Export] public string MissingText { get; set; } = "{0} cards of this deck no longer exist and were taken out";
    [Export] public string LeaveText { get; set; } = "Leave without saving";

    DataManager DataManager = null!;
    DeckGame game = null!;
    DeckInfo opened = null!;
    DeckEditor Editor = null!;
    DeckInfo Deck => Editor.Deck;
    int? deckIndex;

    bool ownedOnly = true;
    bool pickingLead;
    DeckCategory? category;
    string search = "";
    readonly Dictionary<DeckCategory, Button> chips = [];

    // The card in the details, and the cards a swipe there goes through
    string? detailed;
    IReadOnlyList<string> detailedAmong = [];

    Label Sections = null!, StatusLabel = null!;
    Button BackButton = null!, DeckName = null!, SaveButton = null!, ProblemsButton = null!;
    Button UndoButton = null!, SearchButton = null!, OwnedButton = null!, OverviewButton = null!;
    Button AllChip = null!;
    Control Content = null!, DeckPanel = null!, LeadSlot = null!, Chips = null!;
    DeckCardStrip DeckCards = null!, Pool = null!;
    LineEdit SearchBar = null!, NameEdit = null!;
    DeckCardView CardView = null!;
    DeckOverview Overview = null!;
    ConfirmationDialog RenameDialog = null!, UnsavedDialog = null!;

    /// <summary>Call before adding the screen to the tree. A null index makes a new deck in the profile on save.</summary>
    public void Initialize(DeckGame game, DeckInfo deck, int? deckIndex)
    {
        this.game = game;
        opened = deck;
        this.deckIndex = deckIndex;
    }

    // The phone's back button goes back here instead of closing the game
    public override void _EnterTree() => GetTree().QuitOnGoBack = false;
    public override void _ExitTree() => GetTree().QuitOnGoBack = true;

    public override void _Notification(int what)
    {
        if(what == NotificationWMGoBackRequest) GoBack();
    }

    public override void _Ready()
    {
        DataManager = DataManager.Get(this);
        Editor = new(opened, game);

        FindNodes();
        ListenToButtons();
        ListenToCards();
        MakeChips();

        CardView.Use(game.Style.CardDetailsScene ?? throw new InvalidOperationException($"{game.Style.ResourcePath} has no {nameof(game.Style.CardDetailsScene)}"));
        OwnedButton.Visible = game.CountsOwned;
        LeadSlot.Visible = game.LeadSection is not null;

        Render();
        StatusLabel.Text = Editor.Missing.Count > 0 ? string.Format(MissingText, Editor.Missing.Count) : HintText;
    }

    private void FindNodes()
    {
        Content = GetNode<Control>($"%{nameof(Content)}");
        Sections = GetNode<Label>($"%{nameof(Sections)}");
        StatusLabel = GetNode<Label>($"%{nameof(StatusLabel)}");
        BackButton = GetNode<Button>($"%{nameof(BackButton)}");
        DeckName = GetNode<Button>($"%{nameof(DeckName)}");
        SaveButton = GetNode<Button>($"%{nameof(SaveButton)}");
        ProblemsButton = GetNode<Button>($"%{nameof(ProblemsButton)}");
        UndoButton = GetNode<Button>($"%{nameof(UndoButton)}");
        SearchButton = GetNode<Button>($"%{nameof(SearchButton)}");
        OwnedButton = GetNode<Button>($"%{nameof(OwnedButton)}");
        OverviewButton = GetNode<Button>($"%{nameof(OverviewButton)}");
        DeckPanel = GetNode<Control>($"%{nameof(DeckPanel)}");
        LeadSlot = GetNode<Control>($"%{nameof(LeadSlot)}");
        Chips = GetNode<Control>($"%{nameof(Chips)}");
        DeckCards = GetNode<DeckCardStrip>($"%{nameof(DeckCards)}");
        Pool = GetNode<DeckCardStrip>($"%{nameof(Pool)}");
        SearchBar = GetNode<LineEdit>($"%{nameof(SearchBar)}");
        CardView = GetNode<DeckCardView>($"%{nameof(CardView)}");
        Overview = GetNode<DeckOverview>($"%{nameof(Overview)}");
        RenameDialog = GetNode<ConfirmationDialog>($"%{nameof(RenameDialog)}");
        NameEdit = GetNode<LineEdit>($"%{nameof(NameEdit)}");
        UnsavedDialog = GetNode<ConfirmationDialog>($"%{nameof(UnsavedDialog)}");
    }

    private void ListenToButtons()
    {
        BackButton.Pressed += GoBack;
        SaveButton.Pressed += SaveDeck;
        DeckName.Pressed += ShowRenameDialog;
        UndoButton.Pressed += () => Show(Editor.Undo());
        SearchButton.Pressed += ToggleSearch;
        OwnedButton.Pressed += () =>
        {
            ownedOnly = !ownedOnly;
            RenderPool();
        };
        OverviewButton.Pressed += ShowOverview;
        ProblemsButton.Pressed += ShowOverview;

        RenameDialog.RegisterTextEnter(NameEdit);
        RenameDialog.Confirmed += () => Show(Editor.Rename(NameEdit.Text));
        UnsavedDialog.GetLabel().AddThemeFontSizeOverride("font_size", ChipFontSize);
        UnsavedDialog.Confirmed += () =>
        {
            SaveDeck();
            GUIManager.Get(this).OpenMainScreen();
        };
        UnsavedDialog.AddButton(LeaveText).Pressed += () => GUIManager.Get(this).OpenMainScreen();

        SearchBar.TextChanged += text =>
        {
            search = text;
            RenderPool();
        };
        SearchBar.TextSubmitted += _ => SearchBar.ReleaseFocus();
        // While typing, the cards found take the deck's place: the keyboard covers the lower half
        SearchBar.FocusEntered += () => DeckPanel.Hide();
        SearchBar.FocusExited += () => DeckPanel.Show();
    }

    private void ListenToCards()
    {
        Pool.SwipedUp += id => Show(pickingLead ? Editor.SetLead(id) : Editor.Add(id), id);
        Pool.LongPressed += id => Show(pickingLead ? Editor.SetLead(id) : Editor.Fill(id), id);
        Pool.SwipedDown += id => Show(Editor.Remove(id));
        Pool.Pressed += id => ShowDetails(id, Pool.Ids);
        DeckCards.SwipedUp += id => Show(Editor.Add(id), id);
        DeckCards.LongPressed += id => Show(Editor.Fill(id), id);
        DeckCards.SwipedDown += id => Show(Editor.Remove(id));
        DeckCards.Pressed += id => ShowDetails(id, DeckCards.Ids);

        CardView.Added += () => Show(Editor.Add(detailed!), detailed);
        CardView.Removed += () => Show(Deck.LeadId == detailed && !Deck.Cards.ContainsKey(detailed!) ? Editor.RemoveLead() : Editor.Remove(detailed!));
        CardView.LeadPicked += () => Show(Editor.SetLead(detailed!));
        CardView.Stepped += StepDetails;
        Overview.CardPressed += id => ShowDetails(id, game.Sort(Deck.GetAllCards().Keys).ToList());
    }

    #region Deck changes
    // Says what the edit did, and shows the deck when it changed, with the card it put in
    private void Show(DeckEdit? edit, string? added = null)
    {
        if(edit is not { } done) return;
        StatusLabel.Text = done.Message;
        if(!done.Changed) return;
        if(Deck.LeadId is not null) pickingLead = false;
        Render();
        if(added is not null) DeckCards.Reveal(added);
    }

    private void SaveDeck()
    {
        deckIndex = DataManager.Decks.Save(game, Deck.Clone(), deckIndex);
        Editor.MarkSaved();
        StatusLabel.Text = game.Problems(Deck).Count == 0 ? SavedText : SavedUnplayableText;
        RenderHeader();
    }
    #endregion

    #region Rendering
    private void Render()
    {
        RenderHeader();
        RenderChips();
        RenderLead();
        RenderDeck();
        RenderPool();
        if(CardView.Visible && detailed is not null) CardView.Refresh(InfoOf(detailed));
        if(Overview.Visible) ShowOverview();
    }

    private void RenderHeader()
    {
        DeckName.Text = Deck.Name;
        SaveButton.Disabled = !Editor.Dirty && deckIndex is not null;
        UndoButton.Disabled = !Editor.CanUndo;
        Sections.Text = SectionsText();
        var problems = game.Problems(Deck).Count;
        ProblemsButton.Text = problems == 0 ? ReadyText : string.Format(ProblemsText, problems);
        ProblemsButton.Modulate = problems == 0 ? ReadyColor : ProblemColor;
    }

    // The leading card has its own place on the screen, so its section isn't counted
    private string SectionsText() => string.Join("    ", game.Format.Sections
        .Where(section => game.LeadSection is null || !section.IsSame(game.LeadSection))
        .Select(section => string.Format(SectionText, section.Name, game.CountIn(Deck, section),
            section.Size.Min is 0 || section.Size.Min == section.Size.Max ? section.Size.Max : $"{section.Size.Min}-{section.Size.Max}")));

    private void RenderLead()
    {
        if(game.LeadSection is null) return;
        LeadSlot.FreeChildren();
        if(Deck.LeadId is { } lead)
        {
            var card = GetScene<TappableCard>(LeadCardScene);
            card.CardScale = LeadCardScale;
            card.Show(game.CardOf(lead));
            card.Outline = LeadOutline;
            card.Pressed += () => ShowDetails(lead, [ lead ]);
            card.SwipedDown += () => Show(Editor.RemoveLead());
            LeadSlot.AddChild(card);
            return;
        }
        var pick = new Button { Text = string.Format(PickLeadText, game.LeadName), CustomMinimumSize = SizeConstants.CardDefaultSize * LeadCardScale };
        pick.AddThemeFontSizeOverride("font_size", ChipFontSize);
        pick.Pressed += PickLead;
        LeadSlot.AddChild(pick);
    }

    private void RenderDeck() => DeckCards.Show(game.Sort(Deck.Cards.Keys.Where(InCategory))
        .Select(id => new StripCard(id, game.CardOf(id), string.Format(CopiesText, Deck.Cards[id]))));

    private void RenderPool()
    {
        OwnedButton.Text = ownedOnly ? OwnedOnlyText : AllCardsText;
        Pool.Show(game.Sort(PoolIds()).Select(id => new StripCard(id, game.CardOf(id), CountText(id),
            Dimmed: pickingLead ? !Editor.CanLead(id) : !Editor.CanAdd(id))));
    }

    private IEnumerable<string> PoolIds() => game.PoolOf(Deck)
        .Where(id => !game.CountsOwned || !ownedOnly || game.Owned(id) is not 0)
        .Where(id => pickingLead ? game.CanLead(game.CardOf(id)) : InCategory(id))
        .Where(id => search.Length == 0 || game.CardOf(id).Name.ToString().Contains(search.Trim(), StringComparison.OrdinalIgnoreCase));

    private string CountText(string id) => Editor.MostCopies(id) is { } most
        ? string.Format(InDeckText, Deck.GetCount(id), most)
        : string.Format(CopiesText, Deck.GetCount(id));

    private bool InCategory(string id) => category is null || category.Includes(game.CardOf(id));
    #endregion

    #region Chips
    private void MakeChips()
    {
        var group = new ButtonGroup();
        AllChip = MakeChip(group, null);
        AllChip.Text = AllText;
        var pool = game.PoolOf(Deck).Select(game.CardOf).ToList();
        foreach(var kind in game.Categories.Where(kind => pool.Any(kind.Includes))) chips[kind] = MakeChip(group, kind);
        AllChip.SetPressedNoSignal(true);
    }

    private Button MakeChip(ButtonGroup group, DeckCategory? shows)
    {
        var chip = new Button { ToggleMode = true, ButtonGroup = group, CustomMinimumSize = ChipSize };
        chip.AddThemeFontSizeOverride("font_size", ChipFontSize);
        chip.Pressed += () =>
        {
            category = shows;
            pickingLead = false;
            RenderDeck();
            RenderPool();
        };
        Chips.AddChild(chip);
        return chip;
    }

    private void RenderChips()
    {
        var cards = Deck.GetAllCards().Select(card => (Card: game.CardOf(card.Key), Count: card.Value)).ToList();
        foreach(var (kind, chip) in chips)
        {
            var count = cards.Where(card => kind.Includes(card.Card)).Sum(card => card.Count);
            chip.Text = kind.Most is { } most ? string.Format(LimitedChipText, kind.Name, count, most) : string.Format(ChipText, kind.Name, count);
            chip.Modulate = count > kind.Most ? ProblemColor : Colors.White;
        }
    }

    private void PickLead()
    {
        category = null;
        AllChip.ButtonPressed = true;
        pickingLead = true;
        StatusLabel.Text = string.Format(PickingLeadText, game.LeadName);
        RenderDeck();
        RenderPool();
    }
    #endregion

    #region Overlays and dialogs
    private void ShowDetails(string id, IReadOnlyList<string> among)
    {
        detailed = id;
        // As it was when opened: a card taken out mustn't lose its place while it's shown
        detailedAmong = among.ToList();
        CardView.Show(InfoOf(id));
    }

    private void StepDetails(int step)
    {
        var next = detailedAmong.ToList().IndexOf(detailed!) + step;
        if(next >= 0 && next < detailedAmong.Count) ShowDetails(detailedAmong[next], detailedAmong);
    }

    private DeckCardInfo InfoOf(string id)
    {
        var card = game.CardOf(id);
        var count = Editor.MostCopies(id) is { } most ? string.Format(InDeckText, Deck.GetCount(id), most) : Deck.GetCount(id).ToString();
        return new(card,
            game.Owned(id) is { } owned ? string.Format(DetailOwnedText, count, owned) : string.Format(DetailCountsText, count),
            CanAdd: Editor.CanAdd(id),
            CanRemove: Deck.GetCount(id) > 0,
            LeadText: Editor.CanLead(id) ? string.Format(MakeLeadText, game.LeadName) : null);
    }

    private void ShowOverview()
    {
        var cards = Deck.GetAllCards();
        Overview.Show($"{Deck.Name}\n{SectionsText()}", game.Problems(Deck), game.Sort(cards.Keys)
            .GroupBy(id => game.CategoryOf(game.CardOf(id)))
            .Select(group => new OverviewGroup(string.Format(ChipText, group.Key.Name, group.Sum(id => cards[id])).Trim(),
                group.Select(id => new StripCard(id, game.CardOf(id), string.Format(CopiesText, cards[id]))).ToList())));
    }

    private void ToggleSearch()
    {
        SearchBar.Visible = !SearchBar.Visible;
        if(SearchBar.Visible)
        {
            SearchBar.GrabFocus();
            return;
        }
        SearchBar.ReleaseFocus();
        SearchBar.Clear();
        search = "";
        RenderPool();
    }

    private void ShowRenameDialog()
    {
        NameEdit.Text = Deck.Name;
        RenameDialog.PopupCentered();
        NameEdit.GrabFocus();
        NameEdit.SelectAll();
    }

    // Closes what's open on top first
    private void GoBack()
    {
        if(CardView.Visible) CardView.Hide();
        else if(Overview.Visible) Overview.Hide();
        else if(SearchBar.Visible) ToggleSearch();
        else if(Editor.Dirty) UnsavedDialog.PopupCentered();
        else GUIManager.Get(this).OpenMainScreen();
    }

    // The screen ends above the phone's keyboard
    public override void _Process(double delta)
    {
        var keyboard = DisplayServer.HasFeature(DisplayServer.Feature.VirtualKeyboard) && SearchBar.HasFocus() ? DisplayServer.VirtualKeyboardGetHeight() : 0;
        Content.OffsetBottom = -Margin - keyboard * GetViewportRect().Size.Y / Mathf.Max(1, DisplayServer.WindowGetSize().Y);
    }

    /// <summary>The room left around the screen's content.</summary>
    [Export] public float Margin { get; set; } = 16;
    #endregion
}
