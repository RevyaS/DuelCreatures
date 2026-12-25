using ArC.CardGames.WeissSchwarz;
using Godot;

/// <summary>
/// A player's status in one line: how many cards are in the deck, the stock, the clock and the level, and the level again
/// as a gauge, redder the closer the player is to losing. Kept current with the board once it follows a play area.
/// </summary>
[Tool]
public partial class WeissSchwarzStatusBar : Control
{
    readonly record struct Status(int Deck, int Stock, int Clock, int Level)
    {
        public static Status Of(WeissSchwarzPlayArea area) => new(area.Deck.Count, area.Stock.Count, area.Clock.Count, area.Level.Count);
    }

    /// <summary>The opponent's bar: in <see cref="OpponentBox"/>, its gauge leaning the other way.</summary>
    [Export] public bool Opponent { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the player's bar.</summary>
    [Export] public StyleBox? PlayerBox { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the opponent's bar.</summary>
    [Export] public StyleBox? OpponentBox { get; set { field = value; Render(); } }

    [ExportGroup("Editor preview")]
    [Export(PropertyHint.Range, "0,4,1")] public int SampleLevel { get; set { field = value; Render(); } } = 2;

    readonly WhileInTree following = new();

    public override void _Ready() => Render();

    /// <summary>Shows <paramref name="area"/> from now on.</summary>
    public void Follow(WeissSchwarzPlayArea area)
    {
        Show(Status.Of(area));
        following.Follow(this, SettledReading.Of(area.EventBus, this.DependOn<PresentationContext>(), () => Status.Of(area), Show));
    }

    private void Show(Status status)
    {
        GetNode<CountingLabel>("%Deck").CountTo(status.Deck);
        GetNode<CountingLabel>("%Stock").CountTo(status.Stock);
        GetNode<CountingLabel>("%Clock").CountTo(status.Clock);
        GetNode<CountingLabel>("%Level").CountTo(status.Level);
        GetNode<DangerGauge>("%LevelGauge").Value = status.Level;
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        if((Opponent ? OpponentBox : PlayerBox) is { } box) StatusBarParts.Dress(GetNode("%Parts"), box);
        var gauge = GetNode<DangerGauge>("%LevelGauge");
        gauge.Mirrored = Opponent;
        if(Engine.IsEditorHint()) gauge.Value = SampleLevel;
    }
}
