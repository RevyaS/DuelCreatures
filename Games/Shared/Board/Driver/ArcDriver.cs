using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Predefined.Common;
using Godot;

/// <summary>
/// Shows an ArC game on a board scene. Binds the board's zone views to the game's zones by node name (plus the few
/// bound in code), then turns the game's CardsMoved, CardTurned and deck shuffles into zone changes, presented in
/// order. A board script only does:
/// <code>
/// var driver = new ArcDriver(session.EventBus, presenter, sfx);
/// driver.Bind(PlayerHand, board.Player1Area.Hand, BoardSide.Player);   // views outside the naming convention
/// driver.BindBoard(this, board, area => [ area.PendingMaterials ]);   // everything else, by name; hidden zones listed (optional ones need no view)
/// driver.Moves.Animate&lt;Called&gt;(MyMoves.ToCircle).Sound&lt;Called&gt;(MySfx.Call);  // how moves look and sound, by reason
/// driver.Start();                                                      // fails listing every binding problem
/// </code>
/// The work is split: BoardBinder matches views to zones, ShownZones knows which view shows what, MoveRules picks each
/// move's animation and sound; this class passes the game's moves to the views and the views' clicks to the input.
/// Naming: the board scene's unique nodes Player1Area and Player2Area are the play areas (their scene instances hold
/// one unique zone node per zone property, e.g. %MonsterZone1); zones both play areas share are unique nodes of the
/// board scene itself. Nodes under a zone view that bind its zone (IBindable) are bound to it too (its extensions).
/// In debug builds, each time the game settles, every view is checked against its zone once the changes so far are
/// presented, and a mismatch is reported as an error.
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
    /// <summary>A card was dropped on a zone (IZoneView.OfferDrop), for input scopes.</summary>
    public event Action<IZoneView, CardBase, DropChoice, CardBase?>? CardDropped;
    /// <summary>A zone was swiped (IZoneView.SetGestures), for input scopes.</summary>
    public event Action<IZoneView, GestureDetector.SwipeDirection>? Swiped;
    /// <summary>A drag from a zone moved (IZoneView.SetGestures), for input scopes.</summary>
    public event Action<IZoneView, AimStep, Vector2>? Aiming;

    /// <summary>How the game's moves look and sound (see <see cref="MoveRules"/>); set them before <see cref="Start"/>.</summary>
    public MoveRules Moves { get; } = new();

    #region Lookup (ShownZones)
    /// <summary>The node showing each play area (its scene instance on the board), e.g. to aim at a play area itself.</summary>
    public IReadOnlyDictionary<PlayAreaBase, Control> AreaViews => shown.AreaViews;

    /// <summary>Which side of the screen <paramref name="area"/> is on: player 1's is the Player side.</summary>
    public BoardSide SideOf(PlayAreaBase area) => shown.SideOf(area);

    /// <summary>The play area whose view holds <paramref name="node"/>, if any (e.g. a label inside a play area scene).</summary>
    public PlayAreaBase? AreaHolding(Node node) => shown.AreaHolding(node);

    /// <summary>The views shown, by zone.</summary>
    public IEnumerable<IZoneView> Views => shown.Views;

    /// <summary>Whether a view shows <paramref name="zone"/> (a play area may have zones its board doesn't show).</summary>
    public bool Shows(ICardSpace zone) => shown.Shows(zone);

    /// <summary>The view showing <paramref name="zone"/>; fails when no view shows it.</summary>
    public IZoneView ViewOf(ICardSpace zone) => shown.ViewOf(zone);
    #endregion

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
        view.Swiped += (swiped, direction) => Swiped?.Invoke(swiped, direction);
        view.Aiming += (from, step, position) => Aiming?.Invoke(from, step, position);
    }

    // A card is inspected first, while whatever the click answers is still asking (so a listener can tell the click was
    // an answer); a zone that lists its cards does it last, instead
    private void OnClicked(IZoneView view, CardBase? card, BoardSide side)
    {
        if(card is not null && !view.Inspectable && MaySee(view, card, side)) CardInspected?.Invoke(view, card);
        Clicked?.Invoke(view, card);
        // Hidden cards (a deck, an Extra Deck) are only listed to their owner
        if(view.Inspectable && view.Space is not null && (!view.HideCards || side == BoardSide.Player)) ZoneInspected?.Invoke(view);
    }

    // A face-up card, or the player's own card outside a hidden pile or hand (e.g. their Set cards)
    private static bool MaySee(IZoneView view, CardBase card, BoardSide side)
    {
        bool faceUp = view.Displayed.Cards.Any(shown => ReferenceEquals(shown.Card, card) && shown.IsFaceUp);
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
        foreach(var (zone, (view, side, _)) in shown.ByZone)
        {
            view.UseSleeve(secondDeck.Contains(zone) ? sleeves.ForSecondDeck(side) : sleeves.For(side));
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

        subscriptions.Add(eventBus.Subscribe<CardsMoved>(OnCardsMoved));
        subscriptions.Add(eventBus.Subscribe<CardTurned>(OnCardTurned));
        subscriptions.Add(eventBus.Subscribe<DeckShuffledEvent>(shuffled => OnDeckShuffled(shuffled.Deck)));
        if(OS.IsDebugBuild())
        {
            eventBus.Settled += OnSettled;
            subscriptions.Add(new Disposable(() => eventBus.Settled -= OnSettled));
        }
    }

    // One ArC move: the zone it left and the zone it reached each get their change, with their content as of now
    private void OnCardsMoved(CardsMoved moved)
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

    private void OnCardTurned(CardTurned turned)
    {
        if(shown.Find(turned.Space) is { } entry)
        {
            Apply(entry, new ZoneCardTurned(turned.Card, ZoneSnapshot.Of(turned.Space)));
        }
    }

    private void OnDeckShuffled(Deck deck)
    {
        if(shown.Find(deck) is { } entry)
        {
            Apply(entry, new ZoneShuffled(ZoneSnapshot.Of(deck)));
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
