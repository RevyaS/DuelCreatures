using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Rules;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// Shows an ArC game on a board scene: passes the game's moves to the zone views, in order, and the views' clicks to the
/// input. BoardBinder matches views to zones, ShownZones knows which view shows what, MoveRules picks each move's
/// animation and sound.
/// <code>
/// var driver = new ArcDriver(session.EventBus, presenter, sfx);
/// driver.Bind(PlayerHand, board.Player1Area.Hand, BoardSide.Player);   // views outside the naming convention
/// driver.BindBoard(this, board, area => [ area.PendingMaterials ]);   // everything else, by name; hidden zones listed (optional ones need no view)
/// driver.Moves.Animate&lt;Called&gt;(MyMoves.ToCircle).Sound&lt;Called&gt;(MySfx.Call);  // how moves look and sound, by reason
/// driver.Start();                                                      // fails listing every binding problem
/// </code>
/// Naming: the board scene's unique nodes Player1Area and Player2Area hold one unique node per zone property (e.g.
/// %MonsterZone1); zones both share are unique nodes of the board scene. Nodes under a zone view that bind its zone
/// (IBindable) are bound to it too. In debug builds, a view that doesn't match its zone once the game settles is reported.
/// </summary>
public sealed class ArcDriver : IDisposable
{
    readonly EventBus eventBus;
    readonly Presenter presenter;
    readonly SfxBus sfx;
    readonly ShownZones shown = new();
    readonly BoardBinder binder;
    readonly Dictionary<BoardSide, PresentationContext> contexts = [];
    readonly List<IDisposable> subscriptions = [];
    bool started;
    // The sleeve of a zone's face-down cards; null until UseSleeves
    Func<ICardSpace, BoardSide, SleeveInfo>? sleeveOf;

    public ArcDriver(EventBus eventBus, Presenter presenter, SfxBus sfx)
    {
        this.eventBus = eventBus;
        this.presenter = presenter;
        this.sfx = sfx;
        binder = new(shown, Connect);
    }

    /// <summary>A zone view asked to show its whole zone (an Inspectable one was pressed).</summary>
    public event Action<IZoneView>? ZoneInspected;

    /// <summary>A card on the board its viewer may see was clicked, to see its details: face-up, or their own Set cards.</summary>
    public event Action<IZoneView, CardBase>? CardInspected;

    /// <summary>Any zone or card on the board was clicked (the card, or null for the zone itself), for input scopes.</summary>
    public event Action<IZoneView, CardBase?>? Clicked;
    /// <summary>Any zone or card on the board was long pressed (the card, or null for the zone itself), e.g. to list what a zone hides under it.</summary>
    public event Action<IZoneView, CardBase?>? LongPressed;
    public event Action<IZoneView, CardBase, DropChoice, CardBase?>? CardDropped;
    public event Action<IZoneView, GestureDetector.SwipeDirection>? Swiped;
    public event Action<IZoneView, CardBase?, AimStep, Vector2>? Aiming;

    /// <summary>How the game's moves look and sound (see <see cref="MoveRules"/>); set them before <see cref="Start"/>.</summary>
    public MoveRules Moves { get; } = new();

    #region Lookup (ShownZones)
    /// <summary>The node showing each play area (its scene instance on the board), e.g. to aim at a play area itself.</summary>
    public IReadOnlyDictionary<PlayAreaBase, Control> AreaViews => shown.AreaViews;

    /// <summary>Which side of the screen <paramref name="area"/> is on: player 1's is the Player side.</summary>
    public BoardSide SideOf(PlayAreaBase area) => shown.SideOf(area);

    /// <summary>The play area whose view holds <paramref name="node"/>, if any (e.g. a label inside a play area scene).</summary>
    public PlayAreaBase? AreaHolding(Node node) => shown.AreaHolding(node);

    /// <summary>The side of the play area whose view holds <paramref name="node"/>; fails when none does.</summary>
    public BoardSide SideHolding(Node node) => SideOf(AreaHolding(node)
        ?? throw new InvalidOperationException($"{node.GetPath()} must be inside a play area scene to know its side"));

    public IEnumerable<IZoneView> Views => shown.Views;

    /// <summary>Whether a view shows <paramref name="zone"/> (a play area may have zones its board doesn't show).</summary>
    public bool Shows(ICardSpace zone) => shown.Shows(zone);

    /// <summary>The view showing <paramref name="zone"/>; fails when no view shows it.</summary>
    public IZoneView ViewOf(ICardSpace zone) => shown.ViewOf(zone);
    #endregion

    /// <summary>What presents in step with the board for <paramref name="side"/>: the only place a game's contexts are made.</summary>
    public PresentationContext ContextFor(BoardSide side)
    {
        if(!contexts.TryGetValue(side, out var context)) contexts[side] = context = new(presenter, sfx, side);
        return context;
    }

    #region Binding (BoardBinder)
    /// <summary>
    /// Binds a view the naming convention can't reach (e.g. a hand placed outside its play area's scene). Call before
    /// <see cref="BindBoard"/>, which then leaves the zone and the view out.
    /// </summary>
    public void Bind<TView, TZone>(TView view, TZone zone, BoardSide side)
        where TView : Node, IZoneView, IBindable<TZone>
        where TZone : ICardSpace
        => binder.Bind(view, zone, side);

    /// <summary>
    /// Binds one view to several zones that hold a card one at a time (e.g. each play area's resolution zone); it follows
    /// the zone a card arrives in. Call before <see cref="BindBoard"/>, which then leaves the zones and the view out.
    /// </summary>
    public void BindShared<TView>(TView view, IReadOnlyList<ISingleSpace> zones)
        where TView : Node, IShowsSeveralZones, IBindable<ISingleSpace>
        => binder.BindShared(view, zones);

    /// <summary>
    /// Binds the board scene <paramref name="boardScene"/> to <paramref name="board"/> by name (see the class summary).
    /// <paramref name="hidden"/> lists each play area's zones nothing shows; every other zone needs a view.
    /// </summary>
    public void BindBoard<TPlayArea>(Node boardScene, TwoPlayerBoard<TPlayArea> board, Func<TPlayArea, IEnumerable<ICardSpace>>? hidden = null)
        where TPlayArea : PlayAreaBase
        => binder.BindBoard(boardScene, board, hidden);

    /// <summary>
    /// Binds a zone the game adds as it goes (e.g. a circle an effect gives), after <see cref="BindBoard"/>, also while the
    /// game runs. Bind it before a card moves there.
    /// </summary>
    public void BindAdded<TView, TZone>(TView view, TZone zone, BoardSide side)
        where TView : Node, IZoneView, IBindable<TZone>
        where TZone : ICardSpace
    {
        binder.BindAdded(view, zone, side);
        if(sleeveOf is not null) view.UseSleeve(sleeveOf(zone, side));
    }

    /// <summary>
    /// Binds every node under <paramref name="root"/> that shows a <typeparamref name="TModel"/> (IBindable of it or of a
    /// base type), e.g. a phase indicator showing any game's session. Before <see cref="Start"/> its problems are listed
    /// there; after it (nodes outside the board, e.g. the HUD's), it fails at once.
    /// </summary>
    public void BindAll<TModel>(Node root, TModel model) where TModel : notnull
    {
        binder.BindAll(root, model);
        if(started) binder.ThrowIfAny();
    }
    #endregion

    #region Clicks
    // What the player does on a zone view, passed on for the input scopes
    private void Connect(IZoneView view, BoardSide side)
    {
        view.Clicked += (clicked, card) => OnClicked(clicked, card, side);
        view.LongPressed += (pressed, card) => LongPressed?.Invoke(pressed, card);
        view.CardDropped += (target, card, choice, onto) => CardDropped?.Invoke(target, card, choice, onto);
        if(view is ITellsCardsApart several) several.CardAiming += (from, card, step, position) => Aiming?.Invoke(from, card, step, position);
        if(view is not ITakesGestures gestures) return;
        gestures.Swiped += (swiped, direction) => Swiped?.Invoke(swiped, direction);
        gestures.Aiming += (from, step, position) => Aiming?.Invoke(from, null, step, position);
    }

    // A card is inspected first, while whatever the click answers is still asking (so a listener can tell the click was
    // an answer); a zone that lists its cards does it last, instead
    private void OnClicked(IZoneView view, CardBase? card, BoardSide side)
    {
        if(card is not null && !view.Inspectable && MaySee(view, card, side)) CardInspected?.Invoke(view, card);
        Clicked?.Invoke(view, card);
        if(Lists(view, side)) ZoneInspected?.Invoke(view);
    }

    /// <summary>
    /// What a look at <paramref name="point"/> (global) shows, without clicking anything: the topmost card its viewer may see
    /// there, or a view that lists its cards (then no card); null when there is nothing to see.
    /// </summary>
    public (IZoneView View, CardBase? Card)? SeenAt(Vector2 point)
    {
        (IZoneView View, CardBase? Card)? seen = null;
        foreach(var (view, side) in shown.ByZone.Values.Select(entry => (entry.View, entry.Side)))
        {
            // The later in the tree is drawn over the others
            if(!UnderPointer.Contains((Control)view, point) || (seen is { } other && !((Node)view).IsGreaterThan((Node)other.View))) continue;
            if(view.Inspectable)
            {
                if(Lists(view, side)) seen = (view, null);
                continue;
            }
            var card = view is ICardsUnderPointer cards ? cards.CardAt(point) : view.Displayed.Top?.Card;
            if(card is not null && MaySee(view, card, side)) seen = (view, card);
        }
        return seen;
    }

    private static bool Lists(IZoneView view, BoardSide side) => view.Inspectable && view.Space is not null && ListedIn(view, side).Count > 0;

    /// <summary>The cards <paramref name="view"/> lists to its viewer: a hidden pile (an Extra Deck, a G zone) lists all to its owner, only what lies face up to the other player.</summary>
    public IReadOnlyList<CardBase> ListedIn(IZoneView view)
        => ListedIn(view, shown.Find(view.Space ?? throw new InvalidOperationException($"{((Node)view).GetPath()} shows no zone to list"))!.Side);

    private static IReadOnlyList<CardBase> ListedIn(IZoneView view, BoardSide side)
        => ZoneSnapshot.Of(view.Space!).Cards.Where(card => !view.HideCards || side == BoardSide.Player || card.IsFaceUp).Select(card => card.Card).ToList();

    // A face-up card, or the player's own card outside a hidden pile or hand (e.g. their Set cards)
    private static bool MaySee(IZoneView view, CardBase card, BoardSide side)
    {
        bool faceUp = view.Displayed.Cards.Any(shown => shown.Card.IsSame(card) && shown.IsFaceUp);
        return faceUp || (side == BoardSide.Player && !view.HideCards);
    }
    #endregion

    /// <summary>
    /// Face-down cards show <paramref name="sleeves"/>: each zone its side's (shared zones the player's), the zones in
    /// <paramref name="secondDeckZones"/> (holding a second deck's cards, e.g. Hololive's cheer deck and life) the second deck's.
    /// </summary>
    public ArcDriver UseSleeves(BoardSleeves sleeves, IEnumerable<ICardSpace>? secondDeckZones = null)
    {
        var secondDeck = new HashSet<ICardSpace>(secondDeckZones ?? [], ReferenceEqualityComparer.Instance);
        sleeveOf = (zone, side) => secondDeck.Contains(zone) ? sleeves.ForSecondDeck(side) : sleeves.For(side);
        foreach(var (zone, (view, side, _)) in shown.ByZone)
        {
            view.UseSleeve(sleeveOf(zone, side));
        }
        return this;
    }

    #region Running
    /// <summary>Starts showing the game. Fails, listing every binding problem, when the board doesn't match the game.</summary>
    public void Start()
    {
        if(started) throw new InvalidOperationException($"{nameof(ArcDriver)} was already started");
        binder.ThrowIfAny();
        started = true;

        subscriptions.Add(eventBus.Subscribe<CardsMovedEvent>(OnCardsMoved));
        subscriptions.Add(eventBus.Subscribe<CardTurnedEvent>(OnCardTurned));
        subscriptions.Add(eventBus.Subscribe<DeckShuffledEvent>(shuffled => OnDeckShuffled(shuffled.Deck)));
        subscriptions.Add(eventBus.Subscribe<PhaseStartedEvent>(_ => CheckCapacities()));
        if(OS.IsDebugBuild())
        {
            eventBus.Settled += OnSettled;
            subscriptions.Add(new Disposable(() => eventBus.Settled -= OnSettled));
        }
    }

    // One ArC move: the zone it left and the zone it reached each get their change, with their content as of now
    private void OnCardsMoved(CardsMovedEvent moved)
    {
        foreach(var zone in new[] { moved.From, moved.To })
        {
            if(shown.MissingNodeOf(zone) is { } node) throw new InvalidOperationException(
                $"{zone.GetType().Name} is used ({moved.Reason.GetType().Name} moved {string.Join(", ", moved.Cards.Select(card => card.Name))}) but the board doesn't show it: add {node}");
        }
        var from = shown.Find(moved.From);
        var to = shown.Find(moved.To);
        if(from is not null) Apply(from, new ZoneCardsLeft(moved.Cards, to?.View, ZoneSnapshot.Of(moved.From)));
        if(to is not null && to.Shared is not null) ((IShowsSeveralZones)to.View).Follow(moved.To);
        if(to is not null) Apply(to, new ZoneCardsArrived(moved.Cards, from?.View, Moves.MoveFor(moved.Reason, moved.From, moved.To), ZoneSnapshot.Of(moved.To)));
        if(Moves.TrySoundFor(moved.Reason, moved.From, moved.To, out var cue))
        {
            var context = ContextFor(to?.Side ?? from?.Side ?? BoardSide.Both);
            context.Present(() => context.PlaySfx(cue));
        }
        if(shown.FindSideOf(moved.PlayArea) is { } mover && Moves.HoldFor(moved.Reason, mover) is > 0 and var seconds)
        {
            ContextFor(mover).Present(() => Task.Delay(TimeSpan.FromSeconds(seconds)));
        }
    }

    private void OnCardTurned(CardTurnedEvent turned)
    {
        if(shown.Find(turned.Space) is { } entry)
        {
            Apply(entry, new ZoneCardTurned(turned.Card, ZoneSnapshot.Of(turned.Space)));
            if(turned.Orientation is { } orientation && Moves.HoldForTurn(orientation, entry.Side) is > 0 and var seconds)
            {
                ContextFor(entry.Side).Present(() => Task.Delay(TimeSpan.FromSeconds(seconds)));
            }
        }
    }

    private void OnDeckShuffled(Deck deck)
    {
        if(shown.Find(deck) is { } entry)
        {
            Apply(entry, new ZoneShuffled(ZoneSnapshot.Of(deck)));
        }
    }

    // Checked as a phase starts, not on every move: a zone may hold more for a moment (a member bloomed onto, a clock
    // about to level up). Reported, not thrown, so the game goes on
    private void CheckCapacities()
    {
        foreach(var (zone, entry) in shown.ByZone)
        {
            var count = ZoneSnapshot.Of(zone).Count;
            if(count > entry.View.Capacity) GD.PushError($"{nameof(ArcDriver)}: {ZoneDesync.NameOf(entry.View)} has room for {entry.View.Capacity} cards, its zone holds {count}: raise its MaxCards, or 0 for no limit");
        }
    }

    // Runs inside the game's event: a view that can't show a change reports it loudly, but must never stop the game
    // (an exception here would unwind into ArC's move)
    private void Apply(ShownZone entry, ZoneChange change)
    {
        try
        {
            entry.View.Apply(change, ContextFor(entry.Side));
        }
        catch(Exception e)
        {
            GD.PushError($"{nameof(ArcDriver)}: {ZoneDesync.NameOf(entry.View)} couldn't show a {change.GetType().Name}; the game goes on. {e.Message}");
        }
    }

    // The game settled: what every zone holds now must be what the views show once the changes so far are presented
    private Task OnSettled()
    {
        var expected = shown.ByZone.Values
            .DistinctBy(entry => entry.View, ReferenceEqualityComparer.Instance)
            .Select(entry => (entry.View, Zone: ZoneSnapshot.Of(entry.Expected)))
            .ToList();
        presenter.Enqueue(BoardSide.Both, () =>
        {
            foreach(var (view, zone) in expected)
            {
                if(ZoneDesync.Describe(view, zone) is { } mismatch)
                {
                    GD.PushError($"{nameof(ArcDriver)}: {ZoneDesync.NameOf(view)} doesn't match its zone: {mismatch}");
                }
            }
        });
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }
    #endregion
}
