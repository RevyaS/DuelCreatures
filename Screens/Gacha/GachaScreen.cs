using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>Pick a set, then a pack out of its box. Opening a pack hands it to <see cref="PackOpening"/>.</summary>
public partial class GachaScreen : Control
{
    /// <summary>The list of sets' title: {0} is the game's name. A box shows its set's name.</summary>
    [ExportGroup("Sets")]
    [Export] public string SetsTitle { get; set; } = "{0} Gacha";
    /// <summary>{0} is how many tickets the player has.</summary>
    [Export] public string TicketsText { get; set; } = "Tickets: {0}";
    /// <summary>A set's button: {0} is its name, {1} what a pack costs.</summary>
    [Export] public string SetText { get; set; } = "{0}  ({1} tickets per pack)";
    [Export] public float SetButtonHeight { get; set; } = 100;
    [Export] public int SetFontSize { get; set; } = 36;
    /// <summary>There are no sets: {0} is the folder they go in.</summary>
    [Export] public string NoSetsText { get; set; } = "No sets in {0}";

    [ExportGroup("Box")]
    [Export] public Vector2 PackButtonSize { get; set; } = new(200, 330);
    /// <summary>{0} of {1} packs are left, {2} is what one costs.</summary>
    [Export] public string BoxInfoText { get; set; } = "{0}/{1} packs left - {2} tickets per pack";
    [Export] public string OpenedText { get; set; } = "Opened";
    /// <summary>A pack without art: {0} is its number.</summary>
    [Export] public string PackText { get; set; } = "Pack {0}";
    [Export] public string BoxEmptyText { get; set; } = "The box is empty, here's a new one!";
    /// <summary>Asked before a box is reset: {0} is the set's name, {1} how many packs are left.</summary>
    [Export(PropertyHint.MultilineText)] public string ResetBoxText { get; set; } = "Start a new box of {0}? The {1} unopened packs of this box are discarded.";
    [Export] public string BoxResetText { get; set; } = "Started a new box";

    /// <summary>A guaranteed rarity: {0} is its name, {1} of {2} were pulled.</summary>
    [ExportGroup("Guaranteed hits")]
    [Export] public string GuaranteeText { get; set; } = "{0} {1}/{2}";
    /// <summary>Between two guaranteed rarities.</summary>
    [Export] public string GuaranteeSeparator { get; set; } = "   ";
    [Export] public string NoGuaranteesText { get; set; } = "No guaranteed hits";
    /// <summary>On its own line, once every guaranteed hit was pulled.</summary>
    [Export] public string AllPulledText { get; set; } = "All guaranteed hits pulled";

    GachaGame game = null!;

    DataManager DataManager = null!;
    GachaSet? CurrentSet;

    Label Tickets = null!, Title = null!, BoxInfo = null!, Guarantees = null!, StatusLabel = null!;
    Control BoxView = null!;
    DragScrollContainer SetsView = null!, PackScroll = null!;
    VBoxContainer SetList = null!;
    TextureRect BoxImage = null!;
    GridContainer PackGrid = null!;
    Button BackButton = null!, ResetBoxButton = null!;
    PackOpening Opening = null!;
    ConfirmationDialog ResetBoxDialog = null!;

    /// <summary>Whose sets are shown. Call it before the screen is in the tree.</summary>
    public void Initialize(GachaGame game) => this.game = game;

    public override void _Ready()
    {
        DataManager = DataManager.Get(this);

        Tickets = GetNode<Label>($"%{nameof(Tickets)}");
        Title = GetNode<Label>($"%{nameof(Title)}");
        BoxInfo = GetNode<Label>($"%{nameof(BoxInfo)}");
        Guarantees = GetNode<Label>($"%{nameof(Guarantees)}");
        StatusLabel = GetNode<Label>($"%{nameof(StatusLabel)}");
        SetsView = GetNode<DragScrollContainer>($"%{nameof(SetsView)}");
        PackScroll = GetNode<DragScrollContainer>($"%{nameof(PackScroll)}");
        BoxView = GetNode<Control>($"%{nameof(BoxView)}");
        SetList = GetNode<VBoxContainer>($"%{nameof(SetList)}");
        BoxImage = GetNode<TextureRect>($"%{nameof(BoxImage)}");
        PackGrid = GetNode<GridContainer>($"%{nameof(PackGrid)}");
        BackButton = GetNode<Button>($"%{nameof(BackButton)}");
        Opening = GetNode<PackOpening>($"%{nameof(Opening)}");
        ResetBoxDialog = GetNode<ConfirmationDialog>($"%{nameof(ResetBoxDialog)}");
        ResetBoxDialog.Confirmed += ResetBox;

        BackButton.Pressed += BackPressed;
        ResetBoxButton = GetNode<Button>($"%{nameof(ResetBoxButton)}");
        ResetBoxButton.Pressed += ConfirmResetBox;
        Opening.Finished += () =>
        {
            if(CurrentSet is not null) ShowBox(CurrentSet);
        };
        DataManager.Profiles.Changed += RenderTickets;

        RenderTickets();
        ShowSets();
    }

    public override void _ExitTree()
    {
        DataManager.Profiles.Changed -= RenderTickets;
    }

    private void RenderTickets()
    {
        Tickets.Text = string.Format(TicketsText, DataManager.Profiles.Current?.Resources.Tickets ?? 0);
    }

    private void ShowSets()
    {
        CurrentSet = null;
        Title.Text = string.Format(SetsTitle, game.Name);
        StatusLabel.Text = string.Empty;
        SetsView.Show();
        BoxView.Hide();

        SetList.FreeChildren();
        // Missing images only get placeholders, anything else makes the set unusable
        var problems = DataManager.Gacha.ValidateSets(game, checkImages: false);
        foreach(var file in DataManager.Gacha.SetFilesOf(game))
        {
            var set = file.Set;
            var fileProblems = problems.GetValueOrDefault(file.Path);
            var button = new Button
            {
                Text = set is null ? file.Path.GetFile() : string.Format(SetText, set.Name, set.TicketCost),
                Disabled = set is null || fileProblems is not null,
                TooltipText = fileProblems is null ? string.Empty : string.Join("\n", fileProblems),
                CustomMinimumSize = new Vector2(0, SetButtonHeight)
            };
            button.AddThemeFontSizeOverride("font_size", SetFontSize);
            if(set is not null) button.Pressed += () =>
            {
                if(!SetsView.LastGestureWasDrag) ShowBox(set);
            };
            SetList.AddChild(button);

            if(fileProblems is not null)
            {
                GD.PushWarning($"Gacha set {file.Path}: {string.Join(" | ", fileProblems)}");
            }
        }

        if(DataManager.Gacha.SetFilesOf(game).Count == 0)
        {
            StatusLabel.Text = string.Format(NoSetsText, game.SetsDirectory);
        }
    }

    private void ShowBox(GachaSet set)
    {
        bool sameSet = CurrentSet == set;
        CurrentSet = set;
        SetsView.Hide();
        BoxView.Show();

        int packsLeftBefore = DataManager.Profiles.Loaded.GachaBoxes.GetValueOrDefault(set.Id)?.PacksLeft ?? -1;
        var box = DataManager.Gacha.BoxOf(set);
        if(sameSet && packsLeftBefore == 0) StatusLabel.Text = BoxEmptyText;
        else if(!sameSet) StatusLabel.Text = string.Empty;

        Title.Text = set.Name;
        BoxImage.Texture = LoadTexture(set.BoxImage);
        BoxInfo.Text = string.Format(BoxInfoText, box.PacksLeft, box.Packs.Count, set.TicketCost);
        RenderGuarantees(set, box);

        PackGrid.FreeChildren();
        for(int i = 0; i < box.Packs.Count; i++)
        {
            int packIndex = i;
            bool opened = box.Packs[i].Opened;
            var texture = LoadTexture(set.GetPackImage(i));
            var button = new Button
            {
                CustomMinimumSize = PackButtonSize,
                Icon = opened ? null : texture,
                ExpandIcon = true,
                IconAlignment = HorizontalAlignment.Center,
                Text = opened ? OpenedText : texture is null ? string.Format(PackText, i + 1) : string.Empty,
                Disabled = opened
            };
            button.Pressed += () =>
            {
                // A drag to scroll the packs ends on a pack, that's not a pick
                if(!PackScroll.LastGestureWasDrag) OpenPack(set, box, packIndex);
            };
            PackGrid.AddChild(button);
        }
    }

    private void RenderGuarantees(GachaSet set, GachaBox box)
    {
        var progress = GachaService.GetHitProgress(set, box);
        if(progress.Count == 0)
        {
            Guarantees.Text = NoGuaranteesText;
            return;
        }
        Guarantees.Text = string.Join(GuaranteeSeparator, progress.Select(hit => string.Format(GuaranteeText, hit.Rarity.Name, hit.Pulled, hit.Guaranteed)))
            + (progress.All(hit => hit.Done) ? "\n" + AllPulledText : string.Empty);
    }

    private void ConfirmResetBox()
    {
        if(CurrentSet is not GachaSet set) return;

        var box = DataManager.Gacha.BoxOf(set);
        ResetBoxDialog.DialogText = string.Format(ResetBoxText, set.Name, box.PacksLeft);
        ResetBoxDialog.PopupCentered();
    }

    private void ResetBox()
    {
        if(CurrentSet is not GachaSet set) return;

        DataManager.Gacha.ResetBox(set);
        ShowBox(set);
        StatusLabel.Text = BoxResetText;
    }

    private void OpenPack(GachaSet set, GachaBox box, int packIndex)
    {
        if(GachaService.CanOpen(DataManager.Profiles.Loaded, set, box, packIndex) is string problem)
        {
            StatusLabel.Text = problem;
            return;
        }
        StatusLabel.Text = string.Empty;

        var result = DataManager.Gacha.OpenPack(set, packIndex);
        Opening.Open(result, LoadTexture(set.GetPackImage(packIndex)));
    }

    private void BackPressed()
    {
        if(BoxView.Visible) ShowSets();
        else GUIManager.Get(this).OpenMainScreen(game.Cards(DataManager.Decks));
    }

    private static Texture2D? LoadTexture(string path) =>
        !string.IsNullOrEmpty(path) && ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
}
