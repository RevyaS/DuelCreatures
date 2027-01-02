using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using Godot;

namespace ComponentTests.Vanguard;

/// <summary>Vanguard's status bar shows its play area's counts, and opens the triggers seen so far.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed partial class VanguardStatusBarTests : ComponentTestBase
{
    const int MostPhases = 400;

    // Gives the bar what a board would
    private sealed partial class Board : Control, IProvide<PresentationContext>, IProvide<ICardLister>, ICardLister
    {
        public ICardSpace? Listed { get; private set; }
        public PresentationContext Value() => new(new Presenter(), new SfxBus(), BoardSide.Both);
        ICardLister IProvide<ICardLister>.Value() => this;
        public void List(string title, IReadOnlyList<CardBase> cards) => throw new System.NotSupportedException();
        public void List(string title, ICardSpace zone) => Listed = zone;
    }

    [TestCase(Timeout = 60000)]
    public async Task FollowsTheGame()
    {
        var session = new VanguardSessionBuilder()
            .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
            .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        await session.StartGame();
        var area = session.Game.Board.Player1Area;
        var bar = NewBar();
        bar.Bind(area);
        Same(area.Deck.Count, Number(bar, "Deck"), "the deck as the game starts");

        for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++) await session.ExecutePhase();
        // What was read is shown in turn
        await Seconds(0.5f);
        Check(area.Damage > 0, "nobody was damaged");
        Same(area.Deck.Count, Number(bar, "Deck"), "the deck");
        Same(area.SoulBlastAvailable, Number(bar, "SoulBlast"), "Soul Blast");
        Same(area.CounterBlastAvailable, Number(bar, "CounterBlast"), "Counter Blast");
        Same(area.Damage, bar.GetNode<DangerGauge>("%Damage").Value, "the damage");
        var dropped = area.DropZone.Cards.Concat(area.DamageZone.Cards).Concat(area.Soul.Cards).OfType<VanguardCard>();
        Check(Number(bar, "Critical") >= dropped.Count(card => card.Trigger == VanguardTrigger.CRITICAL), "a critical trigger seen isn't counted");
    }

    [TestCase]
    public async Task TheLargestCountsFit()
    {
        var bar = NewBar();
        foreach(var (name, count) in new[] { ("Deck", 50), ("SoulBlast", 20), ("CounterBlast", 10) }) bar.GetNode<CountingLabel>($"%{name}").Value = count;
        await LaidOut();
        var parts = bar.GetNode<Control>("%Parts");
        Check(parts.GetCombinedMinimumSize().X <= 1080 - 2 * parts.Position.X, $"the bar needs {parts.GetCombinedMinimumSize().X}");
    }

    [TestCase]
    public async Task OpensTheTriggersSeen()
    {
        var bar = NewBar();
        await LaidOut();
        bar.GetNode<Button>("%SeenButton").EmitSignal(BaseButton.SignalName.Pressed);
        var popup = bar.GetNode<PopupPanel>("%Seen");
        Check(popup.Visible, "the counts didn't open");
        Check(popup.Size.X > 0 && popup.Position.X >= 0 && popup.Position.X + popup.Size.X <= 1080, $"the counts are off the screen: {popup.Position}, {popup.Size}");
    }

    [TestCase]
    public async Task SoulBlastAndCounterBlastListTheirCards()
    {
        var bar = NewBar();
        var session = new VanguardSessionBuilder()
            .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
            .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        await session.StartGame();
        var area = session.Game.Board.Player1Area;
        bar.Bind(area);
        await LaidOut();
        var board = bar.GetParent<Board>();
        board.Position = new(540, 0);
        await LaidOut();
        await Tap(bar.GetNode<Button>("%SoulBlastButton").GetGlobalRect().GetCenter());
        Check(board.Listed is Soul soul && soul.IsSame(area.Soul), $"SB lists {board.Listed}");
        await Tap(bar.GetNode<Button>("%CounterBlastButton").GetGlobalRect().GetCenter());
        Check(board.Listed is DamageZone damage && damage.IsSame(area.DamageZone), $"CB lists {board.Listed}");
    }

    private VanguardStatusBar NewBar()
    {
        var host = new Board();
        Stage.AddChild(host);
        var bar = GD.Load<PackedScene>("res://Games/Vanguard/HUD/Status/VanguardStatusBar.tscn").Instantiate<VanguardStatusBar>();
        host.AddChild(bar);
        return bar;
    }

    private static int Number(VanguardStatusBar bar, string name) => bar.GetNode<CountingLabel>($"%{name}").Value;
}
