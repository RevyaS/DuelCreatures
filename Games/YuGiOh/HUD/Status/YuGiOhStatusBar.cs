using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// A player's status in one line: how many cards are in the deck, the Extra Deck, the Graveyard and the banished pile,
/// and the life points. The three piles that can be looked through are buttons: pressing one is pressing its pile on the
/// board. Kept current with the board once it follows a play area.
/// </summary>
[Tool]
public partial class YuGiOhStatusBar : Control
{
    readonly record struct Status(int Deck, int ExtraDeck, int Graveyard, int Banished)
    {
        public static Status Of(YuGiOhPlayArea area) => new(area.Deck.Count, area.ExtraMonsterDeck.Count, area.Graveyard.Count, area.BanishZone.Count);
    }

    /// <summary>The opponent's bar: in <see cref="OpponentBox"/>.</summary>
    [Export] public bool Opponent { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the player's bar.</summary>
    [Export] public StyleBox? PlayerBox { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the opponent's bar.</summary>
    [Export] public StyleBox? OpponentBox { get; set { field = value; Render(); } }

    /// <summary>What the buttons say; {0} is the number of cards.</summary>
    [Export] public string ExtraDeckFormat { get; set; } = "EXTRA {0}";
    [Export] public string GraveyardFormat { get; set; } = "GRAVE {0}";
    [Export] public string BanishedFormat { get; set; } = "BANISH {0}";

    readonly WhileInTree following = new();

    public override void _Ready() => Render();

    /// <summary>Shows <paramref name="area"/>, whose piles are on the board <paramref name="driver"/> shows.</summary>
    public void Follow(YuGiOhPlayArea area, ArcDriver driver)
    {
        GetNode<Button>("%ExtraDeck").Presses(area.ExtraMonsterDeck, driver);
        GetNode<Button>("%Graveyard").Presses(area.Graveyard, driver);
        GetNode<Button>("%Banished").Presses(area.BanishZone, driver);
        GetNode<LifePoints>("%LifeReader").Bind(area);
        Show(Status.Of(area));
        following.Follow(this, SettledReading.Of(area.EventBus, this.DependOn<PresentationContext>(), () => Status.Of(area), Show));
    }

    private void Show(Status status)
    {
        GetNode<CountingLabel>("%Deck").CountTo(status.Deck);
        GetNode<Button>("%ExtraDeck").Text = string.Format(ExtraDeckFormat, status.ExtraDeck);
        GetNode<Button>("%Graveyard").Text = string.Format(GraveyardFormat, status.Graveyard);
        GetNode<Button>("%Banished").Text = string.Format(BanishedFormat, status.Banished);
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        if((Opponent ? OpponentBox : PlayerBox) is { } box) StatusBarParts.Dress(GetNode("%Parts"), box);
    }
}
