using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// A player's status in one line: how many cards are in the deck, the cheer deck, the archive, the holo power and the
/// life. Pressing the cheer deck's count opens the cheers seen so far, by colour; pressing the archive's is pressing the
/// archive on the board. Kept current with the board once it follows a play area.
/// </summary>
[Tool]
public partial class HololiveStatusBar : Control
{
    readonly record struct Status(int Deck, int CheerDeck, int Archive, int HoloPower, int Life, SeenCheers Seen)
    {
        public static Status Of(HololivePlayArea area)
            => new(area.Deck.Count, area.CheerDeck.Count, area.Archive.Count, area.HoloPower.Count, area.Life.Count, SeenCheers.Of(area));
    }

    /// <summary>The opponent's bar: in <see cref="OpponentBox"/>, its cheers opening below it.</summary>
    [Export] public bool Opponent { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the player's bar.</summary>
    [Export] public StyleBox? PlayerBox { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the opponent's bar.</summary>
    [Export] public StyleBox? OpponentBox { get; set { field = value; Render(); } }

    /// <summary>What the buttons say; {0} is the number of cards.</summary>
    [Export] public string CheerDeckFormat { get; set; } = "CHEER {0}";
    [Export] public string ArchiveFormat { get; set; } = "ARCHIVE {0}";

    readonly WhileInTree following = new();

    public override void _Ready()
    {
        Render();
        if(Engine.IsEditorHint()) return;
        var cheers = GetNode<Button>("%CheerDeck");
        cheers.Pressed += () => GetNode<PopupPanel>("%Seen").OpenBeside(this, cheers, below: Opponent);
    }

    /// <summary>Shows <paramref name="area"/>, whose archive is on the board <paramref name="driver"/> shows.</summary>
    public void Follow(HololivePlayArea area, ArcDriver driver)
    {
        GetNode<Button>("%Archive").Presses(area.Archive, driver);
        Show(Status.Of(area));
        following.Follow(this, SettledReading.Of(area.EventBus, this.DependOn<PresentationContext>(), () => Status.Of(area), Show));
    }

    private void Show(Status status)
    {
        GetNode<CountingLabel>("%Deck").CountTo(status.Deck);
        GetNode<Button>("%CheerDeck").Text = string.Format(CheerDeckFormat, status.CheerDeck);
        GetNode<Button>("%Archive").Text = string.Format(ArchiveFormat, status.Archive);
        GetNode<CountingLabel>("%HoloPower").CountTo(status.HoloPower);
        GetNode<CountingLabel>("%Life").CountTo(status.Life);
        // One count per colour, named after it
        foreach(var color in SeenCheers.Colors) GetNode<CountingLabel>($"%{color}").Value = status.Seen.Of(color);
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        if((Opponent ? OpponentBox : PlayerBox) is { } box) StatusBarParts.Dress(GetNode("%Parts"), box);
    }
}
