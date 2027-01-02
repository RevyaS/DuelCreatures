using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// The first screen: the profile, its decks and packs, and a tab per game (<see cref="GameTab"/>) to pick what to play.
/// The tabs are switched with a button per game under %Games, which wrap so that every game shows on a phone.
/// A new game is a new tab scene under %TabContainer; nothing here changes.
/// </summary>
public partial class MainScreen : Control
{
    /// <summary>A slot whose profile can't be read, in the list of slots. {0}: the slot's number.</summary>
    [Export] public string DamagedSlotText { get; set; } = "Slot {0} - Damaged";
    /// <summary>Shown when that slot is loaded. {0}: the slot's number.</summary>
    [Export] public string DamagedText { get; set; } = "The profile in slot {0} is damaged and can't be loaded";

    /// <summary>The smallest a game's button gets; as many as fit share a row.</summary>
    [Export] public Vector2 GameButtonSize { get; set; } = new(320, 120);

    TabContainer TabContainer = null!;
    ScrollContainer Scroll = null!;
    HFlowContainer Games = null!;
    Button PlayButton = null!, NewProfile = null!, LoadProfile = null!, EditDecks = null!, Gacha = null!;
    Label ProfileLabel = null!, Tickets = null!;
    AcceptDialog MessageDialog = null!;
    DataManager DataManager = null!;
    Theme GUITheme = null!;

    private GameTab OpenTab => TabContainer.GetCurrentTabControl() as GameTab
        ?? throw new InvalidOperationException($"The {TabContainer.GetCurrentTabControl()?.Name} tab isn't a {nameof(GameTab)}");

    DeckGame? firstGame;

    // The gacha of the open tab's game; null when it has none
    private GachaGame? OpenGacha => DataManager.Gacha.Of(OpenTab.DeckGame);

    /// <summary>The game whose tab is open at first, else the first tab. Call it before the screen is in the tree.</summary>
    public void Initialize(DeckGame game) => firstGame = game;

    public override void _Ready()
    {
        GUITheme = GD.Load<Theme>("res://Resources/Themes/GUITheme.tres");
        DataManager = DataManager.Get(this);
        DataManager.Profiles.Changed += Render;

        Tickets = GetNode<Label>($"%{nameof(Tickets)}");
        ProfileLabel = GetNode<Label>($"%{nameof(ProfileLabel)}");
        MessageDialog = GetNode<AcceptDialog>($"%{nameof(MessageDialog)}");

        NewProfile = GetNode<Button>($"%{nameof(NewProfile)}");
        NewProfile.Pressed += NewProfilePressed;
        LoadProfile = GetNode<Button>($"%{nameof(LoadProfile)}");
        LoadProfile.Pressed += LoadProfilePressed;
        EditDecks = GetNode<Button>($"%{nameof(EditDecks)}");
        EditDecks.Pressed += EditDecksPressed;
        Gacha = GetNode<Button>($"%{nameof(Gacha)}");
        Gacha.Pressed += GachaPressed;

        PlayButton = GetNode<Button>($"%{nameof(PlayButton)}");
        PlayButton.Pressed += () => OpenTab.Play();

        TabContainer = GetNode<TabContainer>($"%{nameof(TabContainer)}");
        if(firstGame is not null)
        {
            TabContainer.CurrentTab = TabContainer.GetTabIdxFromControl(TabContainer.Descendants<GameTab>().Single(tab => tab.DeckGame == firstGame));
        }
        Scroll = GetNode<ScrollContainer>($"%{nameof(Scroll)}");
        Games = GetNode<HFlowContainer>($"%{nameof(Games)}");
        AddGameButtons();
        TabContainer.TabChanged += _ =>
        {
            Scroll.ScrollVertical = 0;
            Render();
        };
        foreach(var tab in TabContainer.Descendants<GameTab>()) tab.Changed += Render;

        Render();
    }

    public override void _ExitTree()
    {
        DataManager.Profiles.Changed -= Render;
    }

    // A button per tab, which opens it
    private void AddGameButtons()
    {
        var group = new ButtonGroup();
        for(int i = 0; i < TabContainer.GetTabCount(); i++)
        {
            int tab = i;
            var button = new Button
            {
                Text = TabContainer.GetTabTitle(tab),
                ToggleMode = true,
                ButtonGroup = group,
                ButtonPressed = tab == TabContainer.CurrentTab,
                CustomMinimumSize = GameButtonSize,
                SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            button.Pressed += () => TabContainer.CurrentTab = tab;
            Games.AddChild(button);
        }
    }

    private void Render()
    {
        PlayButton.Disabled = !OpenTab.CanPlay;

        var profile = DataManager.Profiles.Current;
        ProfileLabel.Text = profile is null
            ? "No Profile"
            : $"{profile.Name} - {profile.Decks.Count + profile.GameDecks.Values.Sum(decks => decks.Count)} decks, {profile.CardCount} cards";
        LoadProfile.Disabled = !DataManager.Profiles.Slots().Any(slot => slot.IsOccupied);
        EditDecks.Disabled = profile is null;
        Gacha.Disabled = profile is null || OpenGacha is null;

        Tickets.Visible = profile is not null;
        if(profile is not null)
        {
            Tickets.Text = $"Tickets: {profile.Resources.Tickets}";
        }
    }

    #region Profiles
    private void NewProfilePressed()
    {
        ShowSlotSelector(SlotSelectorMode.SAVE, slot => DataManager.Profiles.Create(slot, $"Profile {slot.Number}"));
    }

    private void LoadProfilePressed()
    {
        ShowSlotSelector(SlotSelectorMode.LOAD, LoadSlot);
    }

    private void LoadSlot(SaveSlot slot)
    {
        if(DataManager.Profiles.TryRead(slot) is null) ShowMessage(string.Format(DamagedText, slot.Number));
        else DataManager.Profiles.Load(slot);
    }

    private void ShowSlotSelector(SlotSelectorMode mode, Action<SaveSlot> onSelected)
    {
        var dialog = RevGodotCoreSceneFactory.CreateSlotSelectorDialog(DataManager.Profiles.Slots(), mode, DescribeSlot);
        dialog.Theme = GUITheme;
        dialog.MinSize = new Vector2I(900, 800);
        dialog.SlotSelected += onSelected;
        dialog.VisibilityChanged += () =>
        {
            if(!dialog.Visible) dialog.QueueFree();
        };
        AddChild(dialog);
        dialog.PopupCentered();
    }

    private string DescribeSlot(SaveSlot slot)
    {
        if(!slot.IsOccupied) return SlotSelectorDialog.DefaultDescription(slot);
        // One damaged profile mustn't keep the others from being listed
        if(DataManager.Profiles.TryRead(slot) is not { } profile) return string.Format(DamagedSlotText, slot.Number);
        return $"Slot {slot.Number} - {profile.Name} ({slot.LastModified:g})";
    }
    #endregion

    #region Deck editing
    // The decks of the open tab's game, in the order its tab lists them: the trial decks (saved as a new deck), then the profile's
    private void EditDecksPressed()
    {
        var game = OpenTab.DeckGame;
        if(!DataManager.Decks.CanBuild(game) && !CheckCardPool()) return;

        var choices = CopiesToEdit(game, game.TrialCopies())
            .Concat(DataManager.Decks.Of(game)
                .Select((deck, index) => new ChoiceDialog.Choice(DataManager.Decks.Describe(game, deck), () => GUIManager.Get(this).OpenDeckBuilder(game, deck, index), Icon: game.IconOf(deck))))
            .Append(new ChoiceDialog.Choice("+ New Deck", () => ShowNewDecks(game)));
        ChoiceDialog.Show(this, $"Edit {game.Format.Name} Deck", choices);
    }

    private void ShowNewDecks(DeckGame game)
        => ChoiceDialog.Show(this, $"New {game.Format.Name} Deck", CopiesToEdit(game, game.NewDecks()));

    // Each opens in the deck builder as a deck the profile doesn't have yet
    private IEnumerable<ChoiceDialog.Choice> CopiesToEdit(DeckGame game, IEnumerable<NewDeck> starts)
        => starts.Select(start => new ChoiceDialog.Choice(start.Label, () => GUIManager.Get(this).OpenDeckBuilder(game, start.Create(), null), Icon: start.Icon));

    private void GachaPressed()
    {
        if(OpenGacha is not { } gacha) return;
        if(!DataManager.Decks.CanBuild(OpenTab.DeckGame) && !CheckCardPool()) return;
        GUIManager.Get(this).OpenGacha(gacha);
    }

    // Tells the player when the card pool, which decks and packs are made from, isn't generated yet
    private bool CheckCardPool()
    {
        if(DataManager.CardPools.Exists) return true;
        ShowMessage("No card pool yet, run DataGenerators/DataGenerator.tscn and press Generate Card Pools");
        return false;
    }

    private void ShowMessage(string message)
    {
        MessageDialog.DialogText = message;
        MessageDialog.PopupCentered();
    }
    #endregion
}
