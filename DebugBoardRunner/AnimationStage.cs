using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// The zones the sandbox plays animations on: the game's own zone scenes, told of changes as ArcDriver tells them, but
/// without a game behind them. Each animation starts from a fresh stage (<see cref="Reset"/>).
/// </summary>
public partial class AnimationStage : Control
{
    /// <summary>The line battles are drawn with (an AttackIndicator scene).</summary>
    [Export] public PackedScene? IndicatorScene { get; set; }
    /// <summary>How many cards stay in the deck, under those an animation takes.</summary>
    [Export] public int DeckSize { get; set; } = 10;
    /// <summary>Seconds an effect that ends at once (a line, a badge) stays to be seen.</summary>
    [Export] public float HoldTime { get; set; } = 1.2f;

    /// <summary>How many cards move together, where the zones have room for them.</summary>
    public int CardCount { get; set; } = 3;
    /// <summary>The hand shows backs, like the opponent's.</summary>
    public bool HidesHand { get; set; }
    /// <summary>Cards land face down.</summary>
    public bool LandsFaceDown { get; set; }

    /// <summary>An animation failed.</summary>
    public event Action<Exception>? Failed;

    readonly Dictionary<StageZone, IZoneView> views = [];
    readonly Dictionary<StageZone, List<CardSnapshot>> contents = [];
    readonly SfxBus sfx = new();
    IReadOnlyList<CardBase> cards = [];
    Control lineRoom = null!;
    CoinFlip coin = null!;
    DiceRollPanel dice = null!;

    public Presenter Presenter { get; private set; } = new();
    public PresentationContext Context { get; private set; } = null!;
    public CardFlightLayer Flights { get; private set; } = null!;
    public Vector2 Center => GetGlobalRect().GetCenter();

    public override void _Ready()
    {
        foreach(var zone in Enum.GetValues<StageZone>())
        {
            views[zone] = (IZoneView)GetNode($"%{zone}");
            contents[zone] = [];
        }
        views[StageZone.Deck].SetHidden(true);
        Flights = GetNode<CardFlightLayer>("%CardFlights");
        lineRoom = GetNode<Control>("%LineRoom");
        coin = GetNode<CoinFlip>("%CoinFlip");
        dice = GetNode<DiceRollPanel>("%DiceRollPanel");
        coin.Hide();
        GetNode<SfxPlayer>("%SfxPlayer").Listen(sfx);
        Restart();
    }

    public IZoneView View(StageZone zone) => views[zone];

    /// <summary>Clears the stage for <paramref name="game"/>'s next animation, with its timings, sounds, cards and sleeve.</summary>
    public void Reset(SandboxGame game, IReadOnlyList<CardBase> gameCards)
    {
        Restart();
        game.Presentation.Register();
        cards = gameCards;
        foreach(var (zone, view) in views)
        {
            view.Apply(new ZoneCardsLeft(view.Displayed.Cards.Select(shown => shown.Card).ToList(), null, ZoneSnapshot.Empty), null);
            contents[zone].Clear();
            if(CardStyles.For(cards[0]).DefaultSleeve is { } sleeve) view.UseSleeve(sleeve);
        }
        views[StageZone.Hand].SetHidden(HidesHand);
        PutNow(StageZone.Deck, cards.TakeLast(DeckSize).ToList());
    }

    // A new queue, so nothing remembers where the last animation left a card
    private void Restart()
    {
        Presenter.Sightings.UnparkAll();
        Presenter = new() { Flights = Flights };
        Presenter.StepFailed += error => Failed?.Invoke(error);
        Context = new(Presenter, sfx, BoardSide.Player);
    }

    #region Cards
    /// <summary>The first <paramref name="count"/> of the game's cards, the same each time.</summary>
    public IReadOnlyList<CardBase> Take(int count) => cards.Take(count).ToList();

    /// <summary>Puts <see cref="CardCount"/> cards in <paramref name="zone"/>, or one if it holds one.</summary>
    public Task<IReadOnlyList<CardBase>> Put(StageZone zone) => Put(zone, Take(HoldsOne(zone) ? 1 : CardCount));

    public async Task<CardBase> PutOne(StageZone zone) => (await Put(zone, Take(1)))[0];

    /// <summary>Puts <paramref name="put"/> in <paramref name="zone"/> at once, and waits until they're laid out.</summary>
    public async Task<IReadOnlyList<CardBase>> Put(StageZone zone, IReadOnlyList<CardBase> put)
    {
        PutNow(zone, put);
        // Containers place their cards over the next frames
        for(int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        return put;
    }

    private void PutNow(StageZone zone, IReadOnlyList<CardBase> put)
    {
        contents[zone].AddRange(put.Select(card => new CardSnapshot(card, Facing.UP)));
        views[zone].Apply(new ZoneCardsArrived(put, null, default, Snapshot(zone)), null);
    }

    /// <summary>Moves <see cref="CardCount"/> cards as <paramref name="move"/>, or one to or from a zone of one card.</summary>
    public async Task PlayMove(CardMove move, StageZone from, StageZone to)
    {
        var put = await Put(from);
        Move(move, HoldsOne(to) ? [ put[0] ] : put, from, to);
    }

    public void Move(CardMove move, IReadOnlyList<CardBase> moved, StageZone from, StageZone to)
    {
        Leave(from, moved, to);
        Arrive(move, moved, from, to);
    }

    public void Leave(StageZone from, IReadOnlyList<CardBase> left, StageZone? to = null)
    {
        contents[from].RemoveAll(shown => left.Any(card => card.IsSame(shown.Card)));
        views[from].Apply(new ZoneCardsLeft(left, to is { } zone ? views[zone] : null, Snapshot(from)), Context);
    }

    public void Arrive(CardMove move, IReadOnlyList<CardBase> arrived, StageZone from, StageZone to)
    {
        contents[to].AddRange(arrived.Select(card => new CardSnapshot(card, LandsFaceDown ? Facing.DOWN : Facing.UP)));
        views[to].Apply(new ZoneCardsArrived(arrived, views[from], move, Snapshot(to)), Context);
    }

    public void Turn(StageZone zone, CardBase card, Facing facing)
    {
        var index = contents[zone].FindIndex(shown => shown.Card.IsSame(card));
        contents[zone][index] = new(card, facing);
        views[zone].Apply(new ZoneCardTurned(card, Snapshot(zone)), Context);
    }

    /// <summary>Lays <paramref name="card"/> sideways in <paramref name="zone"/>, a zone of one card (e.g. rested), at once.</summary>
    public async Task LaySideways(StageZone zone, CardBase card)
    {
        views[zone].Apply(new ZoneCardTurned(card, Snapshot(zone) with { Orientation = ArC.CardGames.Components.Orientation.HORIZONTAL }), null);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    public void Shuffle() => views[StageZone.Deck].Apply(new ZoneShuffled(Snapshot(StageZone.Deck)), Context);

    private ZoneSnapshot Snapshot(StageZone zone) => new(contents[zone].ToList(), null);

    private static bool HoldsOne(StageZone zone) => zone is StageZone.Zone or StageZone.Target;
    #endregion

    #region Effects
    public Task PlayPoses(PoseFrames frames) => OnACopy(async (copy, rest) =>
    {
        await Flights.PlayPoses(copy, () => rest, frames);
        await Hold();
    });

    public Task PlayKeyframes(Keyframes keyframes) => OnACopy((copy, _) => Flights.PlayKeyframes(copy, keyframes));

    // Keyframes on their own play on a copy of a card on the field
    private async Task OnACopy(Func<Card, Transform2D, Task> play)
    {
        var card = await PutOne(StageZone.Zone);
        var node = views[StageZone.Zone].FindCardNode(card)!;
        var rest = node.GetGlobalTransform();
        using var standIn = new StandIn(Flights, card, rest, true, node.SleeveInfo, node);
        await play(standIn.Copy, rest);
    }

    /// <summary>Plays <paramref name="play"/> with a game's battle lines, cleared after.</summary>
    public async Task WithLines<TLines>(Func<TLines, Task> play) where TLines : ZoneLinesLayer, new()
    {
        var lines = new TLines { IndicatorScene = IndicatorScene };
        lineRoom.AddChild(lines);
        try
        {
            await play(lines);
        }
        finally
        {
            lines.Clear();
            lines.QueueFree();
        }
    }

    /// <summary>Plays <paramref name="play"/> with a game's <paramref name="scene"/> over the stage, removed after.</summary>
    public async Task WithOverlay<TOverlay>(PackedScene scene, Func<TOverlay, Task> play) where TOverlay : Control
    {
        var overlay = scene.Instantiate<TOverlay>();
        lineRoom.AddChild(overlay);
        try
        {
            await play(overlay);
        }
        finally
        {
            overlay.QueueFree();
        }
    }

    public async Task PlaySound(SfxCue cue)
    {
        Context.PlaySfx(cue);
        await Hold();
    }

    public async Task FlipCoin()
    {
        coin.Show();
        try
        {
            await coin.Flip(CoinSide.Heads);
            await coin.Flip(CoinSide.Tails);
            await Hold();
        }
        finally
        {
            coin.Hide();
        }
    }

    public Task RollDie() => dice.Roll(sides: 6, result: 6, mine: true);

    public async Task Hold() => await Flights.Wait(HoldTime);
    #endregion
}
