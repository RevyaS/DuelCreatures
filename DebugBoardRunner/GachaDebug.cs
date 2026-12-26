using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Opens packs of any game's gacha without a profile: run it with F6, pick a game, a set and the hit wanted, and press Open.
/// The box is a real one, only never saved, so its guarantees and its prize can be watched too.
/// </summary>
public partial class GachaDebug : Control
{
    const string OpeningScene = "res://Screens/Gacha/PackOpening.tscn";

    /// <summary>The hit is the one the box has.</summary>
    [Export] public string RolledText { get; set; } = "Hit: as rolled";
    /// <summary>A hit to try: {0} is its rarity.</summary>
    [Export] public string HitText { get; set; } = "Hit: {0}";
    /// <summary>{0} is the set's name, {1} of {2} packs are left, {3} its guaranteed hits so far.</summary>
    [Export(PropertyHint.MultilineText)] public string BoxText { get; set; } = "{0}: {1}/{2} packs left\n{3}";
    /// <summary>One guaranteed rarity: {0} is its id, {1} of {2} were pulled.</summary>
    [Export] public string GuaranteeText { get; set; } = "{0} {1}/{2}";

    OptionButton game = null!, set = null!, hit = null!;
    BaseButton lateHit = null!, lastPack = null!, revealsAll = null!;
    Label box = null!, speedValue = null!;
    Godot.Range speed = null!;
    Control openingRoom = null!, panel = null!;

    // The box and the cards of this run, never saved
    Profile profile = new();
    IReadOnlyList<GachaSet> sets = [];

    private GachaGame Game => GachaGames.All[game.Selected];
    private GachaSet Set => sets[set.Selected];

    /// <summary>The opening being shown, if any.</summary>
    public PackOpening? Opening { get; private set; }

    public override void _Ready()
    {
        game = GetNode<OptionButton>("%Game");
        set = GetNode<OptionButton>("%Set");
        hit = GetNode<OptionButton>("%Hit");
        lateHit = GetNode<BaseButton>("%LateHit");
        lastPack = GetNode<BaseButton>("%LastPack");
        revealsAll = GetNode<BaseButton>("%RevealsAll");
        box = GetNode<Label>("%Box");
        speed = GetNode<Godot.Range>("%Speed");
        speedValue = GetNode<Label>("%SpeedValue");
        openingRoom = GetNode<Control>("%OpeningRoom");
        panel = GetNode<Control>("%Panel");

        speed.ValueChanged += _ => ShowSpeed();
        ShowSpeed();
        GetNode<BaseButton>("%Open").Pressed += OpenPack;
        GetNode<BaseButton>("%NewBox").Pressed += NewBox;

        foreach(var each in GachaGames.All) game.AddItem(each.Name);
        game.ItemSelected += _ => ListSets();
        set.ItemSelected += _ => NewBox();
        game.Select(0);
        ListSets();
    }

    public override void _ExitTree() => Engine.TimeScale = 1;

    private void ShowSpeed()
    {
        Engine.TimeScale = speed.Value;
        speedValue.Text = $"{speed.Value:0.0#}x";
    }

    private void ListSets()
    {
        sets = DataManager.Get(this).Gacha.SetFilesOf(Game)
            .Select(file => file.Set ?? throw new InvalidOperationException($"{file.Path}: {file.Error}"))
            .ToList();
        set.Clear();
        foreach(var each in sets) set.AddItem(each.Name);

        hit.Clear();
        hit.AddItem(RolledText);
        foreach(var rarity in Game.Rarities) hit.AddItem(string.Format(HitText, rarity.Name));
        NewBox();
    }

    private void NewBox()
    {
        CloseOpening();
        profile = new Profile { Name = nameof(GachaDebug) };
        GachaService.ResetBox(profile, Set, Random.Shared);
        ShowBox();
    }

    private void ShowBox()
    {
        var current = profile.GachaBoxes[Set.Id];
        var guarantees = GachaService.GetHitProgress(Set, current).Select(each => string.Format(GuaranteeText, each.Rarity.Id, each.Pulled, each.Guaranteed));
        box.Text = string.Format(BoxText, Set.Name, current.PacksLeft, current.Packs.Count, string.Join("   ", guarantees));
    }

    /// <summary>Shows a pack of <paramref name="wanted"/>'s first set being opened, its hit a <paramref name="wantedHit"/>.</summary>
    public PackResult Open(GachaGame wanted, Rarity wantedHit)
    {
        game.Select(GachaGames.All.ToList().IndexOf(wanted));
        ListSets();
        hit.Select(1 + wanted.Rarities.ToList().IndexOf(wantedHit));
        return OpenNext();
    }

    private void OpenPack() => OpenNext();

    private PackResult OpenNext()
    {
        CloseOpening();
        var current = GachaService.GetBox(profile, Set, Random.Shared);
        int index = current.Packs.FindIndex(pack => !pack.Opened);

        // What's asked for replaces what the box had in this pack
        var pack = current.Packs[index];
        var rarity = hit.Selected == 0 ? Game.GetRarity(pack.Cards[^1].RarityId) : Game.Rarities[hit.Selected - 1];
        if(hit.Selected != 0 || lateHit.ButtonPressed) current.Packs[index] = GachaService.CreatePack(Set, rarity, Random.Shared, lateHit.ButtonPressed ? true : null);
        if(lastPack.ButtonPressed) foreach(var other in current.Packs.Where((_, i) => i != index)) other.Opened = true;

        profile.Resources.Tickets = Set.TicketCost;
        var result = GachaService.OpenPack(profile, Set, index);
        ShowBox();

        // A new one each time, so a pack can be opened while another still plays
        var opening = GD.Load<PackedScene>(OpeningScene).Instantiate<PackOpening>();
        Opening = opening;
        openingRoom.AddChild(opening);
        // Only the looks matter here, so Vanguard's cards don't need a generated card pool that has them all
        if(Game == GachaGames.Vanguard) opening.CardSource = CardRegistry.Game.Create;
        opening.Finished += CloseOpening;
        // A card looked at takes the whole screen
        var card = opening.GetNode<Control>("%CardView");
        card.VisibilityChanged += () => panel.Visible = !card.Visible;
        opening.Dealt += () =>
        {
            if(revealsAll.ButtonPressed) opening.RevealAll();
        };
        var art = Set.GetPackImage(index);
        opening.Open(result, ResourceLoader.Exists(art) ? GD.Load<Texture2D>(art) : null);
        return result;
    }

    private void CloseOpening()
    {
        Opening?.QueueFree();
        Opening = null;
        panel.Show();
    }
}
