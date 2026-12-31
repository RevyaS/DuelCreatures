using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>Dev scene, run it from the editor to change a saved profile's tickets, throw away its gacha boxes, or give it test decks (<see cref="TestDecks"/>).</summary>
public partial class ProfileEditor : Control
{
    /// <summary>Put before a test deck's name in the profile, to tell it from the player's own decks.</summary>
    [Export] public string TestDeckPrefix { get; set; } = "Test: ";

    DataManager DataManager = null!;
    IReadOnlyList<TestDeck> testDecks = [];

    Label ProfileLabel = null!, StatusLabel = null!;
    SpinBox TicketsInput = null!;
    Button LoadButton = null!, Add100Button = null!, Add1000Button = null!, SaveButton = null!, ResetBoxesButton = null!, SelectAllDecksButton = null!, AddDecksButton = null!;
    ItemList TestDeckList = null!;

    public override void _Ready()
    {
        DataManager = DataManager.Get(this);

        ProfileLabel = GetNode<Label>($"%{nameof(ProfileLabel)}");
        StatusLabel = GetNode<Label>($"%{nameof(StatusLabel)}");
        TicketsInput = GetNode<SpinBox>($"%{nameof(TicketsInput)}");
        LoadButton = GetNode<Button>($"%{nameof(LoadButton)}");
        Add100Button = GetNode<Button>($"%{nameof(Add100Button)}");
        Add1000Button = GetNode<Button>($"%{nameof(Add1000Button)}");
        SaveButton = GetNode<Button>($"%{nameof(SaveButton)}");
        ResetBoxesButton = GetNode<Button>($"%{nameof(ResetBoxesButton)}");
        SelectAllDecksButton = GetNode<Button>($"%{nameof(SelectAllDecksButton)}");
        AddDecksButton = GetNode<Button>($"%{nameof(AddDecksButton)}");
        TestDeckList = GetNode<ItemList>($"%{nameof(TestDeckList)}");

        testDecks = TestDecks.All(DataManager.Decks);
        foreach(var deck in testDecks) TestDeckList.AddItem($"{deck.Game.Style.Id} - {deck.Name}");

        LoadButton.Pressed += ShowSlots;
        Add100Button.Pressed += () => TicketsInput.Value += 100;
        Add1000Button.Pressed += () => TicketsInput.Value += 1000;
        SaveButton.Pressed += SaveTickets;
        ResetBoxesButton.Pressed += ResetBoxes;
        SelectAllDecksButton.Pressed += SelectAllDecks;
        AddDecksButton.Pressed += AddTestDecks;

        Render();
    }

    private void ShowSlots()
    {
        var dialog = RevGodotCoreSceneFactory.CreateSlotSelectorDialog(DataManager.Profiles.Slots(), SlotSelectorMode.LOAD);
        dialog.Theme = GD.Load<Theme>("res://Resources/Themes/GUITheme.tres");
        dialog.MinSize = new Vector2I(900, 800);
        dialog.SlotSelected += slot =>
        {
            DataManager.Profiles.Load(slot);
            SetStatus($"Loaded slot {slot.Number}");
            Render();
        };
        dialog.VisibilityChanged += () =>
        {
            if(!dialog.Visible) dialog.QueueFree();
        };
        AddChild(dialog);
        dialog.PopupCentered();
    }

    private void SaveTickets()
    {
        var profile = DataManager.Profiles.Current;
        if(profile is null) return;

        profile.Resources.Tickets = (int)TicketsInput.Value;
        DataManager.Profiles.Save();
        SetStatus($"Saved {profile.Resources.Tickets} tickets");
    }

    private void ResetBoxes()
    {
        var profile = DataManager.Profiles.Current;
        if(profile is null) return;

        int boxes = profile.GachaBoxes.Count;
        profile.GachaBoxes.Clear();
        DataManager.Profiles.Save();
        SetStatus($"Removed {boxes} gacha boxes, the next pull rolls new ones");
    }

    private void SelectAllDecks()
    {
        for(int i = 0; i < TestDeckList.ItemCount; i++) TestDeckList.Select(i, single: false);
    }

    private void AddTestDecks()
    {
        var profile = DataManager.Profiles.Current;
        if(profile is null) return;

        var picked = TestDeckList.GetSelectedItems().Select(index => testDecks[index]).ToList();
        if(picked.Count == 0)
        {
            SetStatus("Pick the test decks to add first");
            return;
        }
        List<string> added = [], skipped = [];
        foreach(var deck in picked)
        {
            if(deck.AddTo(profile, TestDeckPrefix + deck.Name) is { } same) skipped.Add($"{deck.Name} (same cards as {same.Name})");
            else added.Add(deck.Name);
        }
        DataManager.Profiles.Save();
        TestDeckList.DeselectAll();
        List<string> status = [];
        if(added.Count > 0) status.Add($"Added {string.Join(", ", added)}");
        if(skipped.Count > 0) status.Add($"Already there: {string.Join(", ", skipped)}");
        SetStatus(string.Join("\n", status));
    }

    private void Render()
    {
        var profile = DataManager.Profiles.Current;
        bool loaded = profile is not null;
        ProfileLabel.Text = loaded ? $"{profile!.Name} (slot {DataManager.Profiles.CurrentSlot!.Number})" : "No profile, load one";
        TicketsInput.Value = profile?.Resources.Tickets ?? 0;
        TicketsInput.Editable = loaded;
        Add100Button.Disabled = Add1000Button.Disabled = SaveButton.Disabled = ResetBoxesButton.Disabled = AddDecksButton.Disabled = !loaded;
    }

    private void SetStatus(string status) => StatusLabel.Text = status;
}
