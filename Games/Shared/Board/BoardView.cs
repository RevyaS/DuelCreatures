using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// The root of a game's board scene: <see cref="Show"/> binds a started session to it (%PlayerHand and %OppHand to the
/// hands, every other zone by name). A game says only what differs, in <see cref="Configure"/>. A game whose components
/// need the session provides it from <see cref="Session"/> (C# can't provide a type parameter here).
/// </summary>
public abstract partial class BoardView<TSession, TPlayArea> : Control, IProvide<PresentationContext>, IProvide<ArcDriver>
    where TSession : GameSession
    where TPlayArea : PlayAreaBase
{
    // Everything that wants a sound raises it here (see PresentationConfig for which sides play)
    public SfxBus Sfx { get; } = new();

    ZoneView PlayerHand = null!;
    ZoneView OppHand = null!;

    TSession? session;
    ArcDriver? driver;
    BoardSounds? sounds;
    CardStatsInPlay? cardStats;

    PresentationContext IProvide<PresentationContext>.Value() => (driver ?? throw NotShown<PresentationContext>()).ContextFor(BoardSide.Both);
    ArcDriver IProvide<ArcDriver>.Value() => driver ?? throw NotShown<ArcDriver>();

    protected TSession Session => session ?? throw NotShown<TSession>();

    private InvalidOperationException NotShown<T>() => new($"{Name} provides a {typeof(T).Name} once it shows a game ({nameof(Show)})");

    public override void _Ready()
    {
        PlayerHand = GetNode<ZoneView>($"%{nameof(PlayerHand)}");
        OppHand = GetNode<ZoneView>($"%{nameof(OppHand)}");
        // The game's own timings and sounds, on top of the shared ones (it may replace them)
        Presentation.Register();
        GetNode<SfxPlayer>("%SfxPlayer").Listen(Sfx);
    }

    public override void _ExitTree()
    {
        cardStats?.Dispose();
        sounds?.Dispose();
    }

    /// <summary>The play areas of <paramref name="session"/>'s game: player 1's, the human's, and player 2's.</summary>
    public (TPlayArea Player, TPlayArea Opponent) AreasOf(TSession session)
    {
        var board = BoardOf(session);
        return (board.Player1Area, board.Player2Area);
    }

    protected abstract TwoPlayerBoard<TPlayArea> BoardOf(TSession session);

    /// <summary>
    /// The zones of a play area that nothing on the board shows (e.g. Vanguard's soul, listed from the vanguard); none
    /// unless the game says. The optional zones every play area has (resolution, check zone) need no listing: a board
    /// without a view for one binds without it, and fails if a card ever moves there.
    /// </summary>
    protected virtual ICardSpace[] HiddenZones(TPlayArea area) => [];

    /// <summary>The play area's zones holding a second deck's cards (e.g. Hololive's cheer deck), shown in the style's SecondDeckSleeve.</summary>
    protected virtual IEnumerable<ICardSpace> SecondDeckZones(TPlayArea area) => [];

    /// <summary>What only this game binds or sets up on the driver (move animations, session components), before it starts.</summary>
    protected virtual void Configure(ArcDriver driver, TSession session) {}

    /// <summary>What only this game shows after each move the driver shows (e.g. a state read from it), once the driver started.</summary>
    protected virtual void OnStarted(ArcDriver driver, TSession session) {}

    /// <summary>The game's timings, sounds and volumes (a GamePresentation); the shared ones unless the game says.</summary>
    protected virtual GamePresentation Presentation { get; } = new DefaultPresentation();

    /// <summary>The stats the game shows on the slots of its cards in play, for a prompt showing one of them again.</summary>
    public IReadOnlyList<FieldStat> FieldStats => Presentation.FieldStats;

    /// <summary>The sound <paramref name="button"/> makes when pressed; null: none.</summary>
    public SfxCue? SoundOf(BoardButton button) => Presentation.ButtonSounds.TryGetValue(button, out var cue) ? cue : null;

    /// <summary>The sound a prompt's <paramref name="button"/> makes when pressed; null: none.</summary>
    public SfxCue? SoundOf(PromptButton button) => Presentation.PromptSounds.TryGetValue(button, out var cue) ? cue : null;

    /// <summary>What plays as the game's result shows; null: nothing.</summary>
    public SfxCue? SoundOfResult(bool playerWins) => Presentation.SoundOfResult(playerWins);

    /// <summary>
    /// Which sounds the game's events play, all in one place (see <see cref="BoardSounds"/>): the common ones (a draw, a
    /// shuffle) unless the game says otherwise.
    /// </summary>
    protected virtual void Sounds(BoardSounds sounds, TSession session) => Presentation.Sounds(sounds);

    /// <summary>
    /// Shows <paramref name="session"/> on this board (once its game has started, so every zone exists), face-down cards
    /// in <paramref name="sleeves"/>. <paramref name="resolution"/> shows both play areas' resolution zones (one slot on
    /// the HUD, outside the board); without it the board must show them itself.
    /// </summary>
    public ArcDriver Show(TSession session, Presenter presenter, BoardSleeves sleeves, CardSlot? resolution = null)
    {
        if(driver is not null) throw new InvalidOperationException($"{Name} already shows a game");
        this.session = session;

        var board = BoardOf(session);
        driver = new ArcDriver(session.EventBus, presenter, Sfx);
        driver.Bind(PlayerHand, board.Player1Area.Hand, BoardSide.Player);
        driver.Bind(OppHand, board.Player2Area.Hand, BoardSide.Opponent);
        if(resolution is not null) driver.BindShared(resolution, [board.Player1Area.Resolution, board.Player2Area.Resolution]);
        // Every other zone, and anything else in the play area scenes, by name
        driver.BindBoard(this, board, area => HiddenZones(area));
        Presentation.ShowMoves(driver.Moves);
        Configure(driver, session);
        sounds = new BoardSounds(session.EventBus, presenter, Sfx, board.Player1Area, board.Player2Area, session.SideOf);
        Sounds(sounds, session);
        driver.UseSleeves(sleeves, new[] { board.Player1Area, board.Player2Area }.SelectMany(SecondDeckZones));
        driver.Start();
        OnStarted(driver, session);
        if(Presentation.FieldStats.Count > 0) cardStats = new CardStatsInPlay(session.EventBus, driver, Presentation.FieldStats);
        return driver;
    }
}
