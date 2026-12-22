using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Predefined.Common;
using Godot;

/// <summary>A view matched to a zone by name that isn't a zone view (IZoneView), so nothing would show the zone.</summary>
public sealed record NotAZoneView(string Path, string Name, Type ViewType) : BindingProblem(Path, Name)
{
    public override string Describe() => $"the {ViewType.Name} matches a zone but isn't a zone view; use a zone scene (CardSlot, CardBox, CardLineStaticBound, CardLineDynamicBound, HandZone, StackZone)";
}

/// <summary>A zone bound to two views.</summary>
public sealed record ZoneBoundTwice(string Path, string Name, Type ZoneType) : BindingProblem(Path, Name)
{
    public override string Describe() => $"the {ZoneType.Name} is already shown by another view";
}

/// <summary>
/// Shows an ArC game on a board scene. Binds the board's zone views to the game's zones by node name (plus the few
/// bound in code), then turns the game's CardsMoved, CardTurned and deck shuffles into zone changes, presented in
/// order. A board script only does:
/// <code>
/// var driver = new ArcDriver(session.EventBus, presenter, sfx);
/// driver.Bind(PlayerHand, board.Player1Area.Hand, BoardSide.Player);   // views outside the naming convention
/// driver.BindBoard(this, board, area => [ area.PendingMaterials ]);   // everything else, by name; hidden zones listed (optional ones need no view)
/// driver.Animate&lt;Called&gt;(MyMoves.ToCircle).Sound&lt;Called&gt;(MySfx.Call);  // how moves look and sound, by reason
/// driver.Start();                                                      // fails listing every binding problem
/// </code>
/// Naming: the board scene's unique nodes Player1Area and Player2Area are the play areas (their scene instances hold
/// one unique zone node per zone property, e.g. %MonsterZone1); zones both play areas share are unique nodes of the
/// board scene itself. Nodes under a zone view that bind its zone (IBindable) are bound to it too (its extensions).
/// In debug builds, each time the game settles, every view is checked against its zone once the changes so far are
/// presented, and a mismatch is reported as an error.
/// </summary>
public sealed class ArcDriver : IDisposable
{
    // Shared: every zone the view shows, when it shows several (BindShared)
    sealed record Shown(IZoneView View, BoardSide Side, IReadOnlyList<ICardSpace>? Shared = null);

    readonly EventBus eventBus;
    readonly Presenter presenter;
    readonly SfxBus sfx;
    readonly Dictionary<ICardSpace, Shown> shown = new(ReferenceEqualityComparer.Instance);
    readonly HashSet<Node> boundInCode = [];
    readonly Dictionary<Type, CardMove> moveAnimations = [];
    readonly Dictionary<Type, SfxCue> moveSounds = [];
    readonly Dictionary<Type, (float Seconds, BoardSide Sides)> moveHolds = [];
    readonly Dictionary<BoardSide, PresentationContext> contexts = [];
    readonly BindingReport report = new();
    readonly List<IDisposable> subscriptions = [];
    bool started;
    bool boardBound;

    public ArcDriver(EventBus eventBus, Presenter presenter, SfxBus sfx)
    {
        this.eventBus = eventBus;
        this.presenter = presenter;
        this.sfx = sfx;
    }

    /// <summary>A zone view asked to show its whole zone (an Inspectable CardLineStaticBound or StackZone was pressed).</summary>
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

    readonly Dictionary<PlayAreaBase, Control> areaViews = new(ReferenceEqualityComparer.Instance);
    /// <summary>The node showing each play area (its scene instance on the board), e.g. to aim at a play area itself.</summary>
    public IReadOnlyDictionary<PlayAreaBase, Control> AreaViews => areaViews;

    readonly Dictionary<PlayAreaBase, BoardSide> areaSides = new(ReferenceEqualityComparer.Instance);
    /// <summary>Which side of the screen <paramref name="area"/> is on: player 1's is the Player side.</summary>
    public BoardSide SideOf(PlayAreaBase area) => areaSides.TryGetValue(area, out var side)
        ? side
        : throw new InvalidOperationException($"No play area view shows this {area.GetType().Name}");

    /// <summary>The play area whose view holds <paramref name="node"/>, if any (e.g. a label inside a play area scene).</summary>
    public PlayAreaBase? AreaHolding(Node node) => areaViews.FirstOrDefault(view => view.Value.IsAncestorOf(node)).Key;

    /// <summary>The views shown, by zone.</summary>
    public IEnumerable<IZoneView> Views => shown.Values.Select(entry => entry.View);

    /// <summary>Whether a view shows <paramref name="zone"/> (a play area may have zones its board doesn't show).</summary>
    public bool Shows(ICardSpace zone) => shown.ContainsKey(zone);

    /// <summary>The view showing <paramref name="zone"/>; fails when no view shows it.</summary>
    public IZoneView ViewOf(ICardSpace zone) => shown.TryGetValue(zone, out var entry)
        ? entry.View
        : throw new InvalidOperationException($"No view shows this {zone.GetType().Name}");

    public PresentationContext ContextFor(BoardSide side)
    {
        if(!contexts.TryGetValue(side, out var context)) contexts[side] = context = new(presenter, sfx, side);
        return context;
    }

    #region Binding
    /// <summary>
    /// Binds a view the naming convention can't reach (e.g. a hand placed outside its play area's scene). Call before
    /// <see cref="BindBoard"/>, which then leaves the zone and the view out.
    /// </summary>
    public void Bind<TView, TZone>(TView view, TZone zone, BoardSide side)
        where TView : Node, IZoneView, IBindable<TZone>
        where TZone : ICardSpace
    {
        if(boardBound) throw new InvalidOperationException($"Bind {view.Name} before {nameof(BindBoard)}, so the board leaves it out");
        boundInCode.Add(view);
        Register(view, zone, side, view.GetParent()?.Name ?? "", view.Name);
    }

    /// <summary>
    /// Binds one view to several zones that hold a card one at a time (e.g. each play area's resolution zone, shown by
    /// one slot on the HUD: only one player plays an ability card at a time). The view follows the zone a card arrives
    /// in. Call before <see cref="BindBoard"/>, which then leaves the zones and the view out.
    /// </summary>
    public void BindShared<TView>(TView view, IReadOnlyList<ISingleSpace> zones)
        where TView : Node, IShowsSeveralZones, IBindable<ISingleSpace>
    {
        if(boardBound) throw new InvalidOperationException($"Bind {view.Name} before {nameof(BindBoard)}, so the board leaves it out");
        if(zones.Count == 0) throw new ArgumentException($"{view.Name} needs a zone to show", nameof(zones));
        boundInCode.Add(view);
        var path = view.GetParent()?.Name ?? "";
        if(!Bindings.TryBind(view, zones[0], path, view.Name, report)) return;
        Register(view, zones[0], BoardSide.Both, path, view.Name, alreadyBound: true, shared: zones);
        foreach(var zone in zones.Skip(1))
        {
            if(shown.ContainsKey(zone)) report.Add(new ZoneBoundTwice(path, view.Name, zone.GetType()));
            else shown[zone] = new(view, BoardSide.Both, zones);
        }
    }

    /// <summary>
    /// Binds the board scene <paramref name="boardScene"/> to <paramref name="board"/> by name (see the class summary).
    /// <paramref name="hidden"/> lists each play area's zones nothing shows (e.g. cards waiting to become XYZ
    /// materials); every other zone needs a view.
    /// </summary>
    public void BindBoard<TPlayArea>(Node boardScene, TwoPlayerBoard<TPlayArea> board, Func<TPlayArea, IEnumerable<ICardSpace>>? hidden = null)
        where TPlayArea : PlayAreaBase
    {
        if(boardBound) throw new InvalidOperationException($"{nameof(BindBoard)} was already called");
        boardBound = true;

        var boardPath = boardScene.Name.ToString();
        var boardNodes = UniqueNodes.Of(boardScene);
        var boundZones = new HashSet<ICardSpace>(shown.Keys, ReferenceEqualityComparer.Instance);

        // Zones both play areas share: unique nodes of the board scene itself
        var sharedZones = PropertiesOf<ICardSpace>(board).Where(zone => !boundZones.Contains(zone.Value)).ToDictionary();
        var boardViews = ZoneCandidates(boardScene);
        foreach(var (name, zone, view) in Bindings.BindByName(sharedZones, boardViews, boardPath, report))
        {
            Register(view, zone, BoardSide.Both, boardPath, name, alreadyBound: true);
            boundZones.Add(zone);
        }

        foreach(var (areaName, area) in PropertiesOf<TPlayArea>(board))
        {
            var side = ReferenceEquals(area, board.Player1Area) ? BoardSide.Player : BoardSide.Opponent;
            areaSides[area] = side;
            if(!boardNodes.TryGetValue(areaName, out var areaNode))
            {
                report.Add(new MissingView(boardPath, areaName, area.GetType()));
                continue;
            }
            if(areaNode is Control areaControl) areaViews[area] = areaControl;
            // Whatever in the play area scene shows the play area itself (e.g. its life points), wherever it is
            foreach(var node in areaNode.Descendants().Prepend(areaNode).Where(node => node is not IZoneView && Shows(node, area)))
            {
                Bindings.TryBind(node, area, boardPath, $"{areaName}/{node.Name}", report);
            }

            var hiddenZones = new HashSet<ICardSpace>(hidden?.Invoke(area) ?? [], ReferenceEqualityComparer.Instance);
            var zones = area.ZonesByName
                .Where(zone => !boundZones.Contains(zone.Value) && !hiddenZones.Contains(zone.Value))
                .ToDictionary();
            var views = ZoneCandidates(areaNode);
            var areaPath = $"{boardPath}/{areaName}";
            // The core's optional zones need a view only when the game uses them: one left out fails on its first move
            foreach(var (name, zone) in zones.Where(zone => IsOptional(zone.Value) && !views.ContainsKey(zone.Key)).ToList())
            {
                zones.Remove(name);
                unshownOptional[zone] = $"{areaPath}/%{name}";
            }
            foreach(var (name, zone, view) in Bindings.BindByName(zones, views, areaPath, report))
            {
                Register(view, zone, side, areaPath, name, alreadyBound: true);
            }
        }
    }

    /// <summary>
    /// The zones every play area has (<see cref="PlayAreaBase"/>) that a game may never use: the resolution zone (a game
    /// whose ability cards have zones of their own) and the core's check zone (a game without top card checks, or with a
    /// check zone of its own). A board without a view for one binds without it; a card moving into or out of it fails.
    /// </summary>
    private static bool IsOptional(ICardSpace zone) => zone is ResolutionZone or CheckZone;

    // The optional zones the board doesn't show, with the node that would show them
    readonly Dictionary<ICardSpace, string> unshownOptional = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Binds every node under <paramref name="root"/> that shows a <typeparamref name="TModel"/> (IBindable of it or
    /// of a base type), e.g. a phase indicator showing any game's session.
    /// </summary>
    public void BindAll<TModel>(Node root, TModel model) where TModel : notnull
    {
        foreach(var node in root.Descendants().Where(node => Shows(node, model)))
        {
            Bindings.TryBind(node, model, root.Name, node.Name, report);
        }
    }

    private void Register(Node view, ICardSpace zone, BoardSide side, string path, string name, bool alreadyBound = false, IReadOnlyList<ICardSpace>? shared = null)
    {
        if(view is not IZoneView zoneView)
        {
            report.Add(new NotAZoneView(path, name, view.GetType()));
            return;
        }
        if(shown.ContainsKey(zone))
        {
            report.Add(new ZoneBoundTwice(path, name, zone.GetType()));
            return;
        }
        if(!alreadyBound && !Bindings.TryBind(view, zone, path, name, report)) return;
        shown[zone] = new(zoneView, side, shared);

        if(view is CardLineStaticBound line) line.InspectRequested += OnInspectRequested;
        // A pile hiding its cards (a deck, an Extra Deck) only lists them to its owner
        if(view is StackZone stack) stack.InspectRequested += inspected =>
        {
            if(!stack.HideCards || side == BoardSide.Player) OnInspectRequested(inspected);
        };
        zoneView.Clicked += (clicked, card) => OnClicked(clicked, card, side);
        zoneView.LongPressed += (pressed, card) => LongPressed?.Invoke(pressed, card);
        zoneView.CardDropped += (target, card, choice, onto) => CardDropped?.Invoke(target, card, choice, onto);
        zoneView.Swiped += (swiped, direction) => Swiped?.Invoke(swiped, direction);
        zoneView.Aiming += (from, step, position) => Aiming?.Invoke(from, step, position);

        // Its extensions: the nodes under it that show its zone
        foreach(var extension in view.Descendants().Where(node => node is not IZoneView && Bindings.IsBindable(node)))
        {
            Bindings.TryBind(extension, zone, $"{path}/{name}", extension.Name, report);
        }
    }

    private void OnInspectRequested(IZoneView view) => ZoneInspected?.Invoke(view);

    // Inspected first, while whatever the click answers is still asking (so a listener can tell the click was an answer)
    private void OnClicked(IZoneView view, CardBase? card, BoardSide side)
    {
        // Zones that list their cards when pressed show the list instead
        if(card is not null && view is not (CardLineStaticBound { Inspectable: true } or StackZone { Inspectable: true }) && MaySee(view, card, side))
        {
            CardInspected?.Invoke(view, card);
        }
        Clicked?.Invoke(view, card);
    }

    // A face-up card, or the player's own card outside a hidden pile or hand (e.g. their Set cards)
    private static bool MaySee(IZoneView view, CardBase card, BoardSide side)
    {
        bool faceUp = view.Displayed.Cards.Any(shown => ReferenceEquals(shown.Card, card) && shown.IsFaceUp);
        bool hidden = view is StackZone { HideCards: true } or CardLineDynamicBound { HideCards: true } or CardLineStaticBound { HideCards: true };
        return faceUp || (side == BoardSide.Player && !hidden);
    }

    // The unique nodes of a scene that are meant to show a zone: zone views, and nodes binding a kind of zone (which
    // are then reported, not being zone views). Others, like a label showing life points, aren't matched to zones.
    private Dictionary<string, Node> ZoneCandidates(Node scene) => UniqueNodes.BindableOf(scene)
        .Where(view => !boundInCode.Contains(view.Value) && ShowsZones(view.Value))
        .ToDictionary();

    // Whether the node binds a model of the kind of model (IBindable of its type or a base type)
    private static bool Shows(Node node, object model) => Bindings.ModelTypesOf(node.GetType()).Any(type => type.IsInstanceOfType(model));

    private static bool ShowsZones(Node node)
        => node is IZoneView || Bindings.ModelTypesOf(node.GetType()).Any(type => typeof(ICardSpace).IsAssignableFrom(type));

    // The public properties of `model` holding a T, by property name
    private static Dictionary<string, T> PropertiesOf<T>(object model) where T : class => model.GetType()
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(property => property.CanRead && property.GetIndexParameters().Length == 0 && typeof(T).IsAssignableFrom(property.PropertyType))
        .Select(property => (property.Name, Value: property.GetValue(model) as T))
        .Where(found => found.Value is not null)
        .ToDictionary(found => found.Name, found => found.Value!);
    #endregion

    #region Moves
    /// <summary>
    /// Animates moves for <typeparamref name="TReason"/> (or a reason deriving from it) as <paramref name="move"/>, for
    /// its timing (PresentationConfig). The most specific registered reason type wins.
    /// </summary>
    public ArcDriver Animate<TReason>(CardMove move) where TReason : IMoveReason
    {
        moveAnimations[typeof(TReason)] = move;
        return this;
    }

    /// <summary>
    /// Plays <paramref name="cue"/> when cards moved for <typeparamref name="TReason"/> (or a reason deriving from it)
    /// have arrived, e.g. a ride's sound once the new vanguard is on its circle. The most specific registered reason wins.
    /// </summary>
    public ArcDriver Sound<TReason>(SfxCue cue) where TReason : IMoveReason
    {
        moveSounds[typeof(TReason)] = cue;
        return this;
    }

    /// <summary>
    /// Holds the board for <paramref name="seconds"/> once cards moved for <typeparamref name="TReason"/> have arrived,
    /// so they can be read before the game goes on (e.g. a drive check), when the side that moved them is one of
    /// <paramref name="sides"/> (e.g. only the opponent's guards: the player placed their own). Not an animation: it
    /// holds even when animations are off.
    /// </summary>
    public ArcDriver Hold<TReason>(float seconds, BoardSide sides = BoardSide.Both) where TReason : IMoveReason
    {
        moveHolds[typeof(TReason)] = (seconds, sides);
        return this;
    }

    // The reason's own type, then its base types, then its interfaces
    private static bool TryFind<T>(Dictionary<Type, T> byReason, IMoveReason reason, out T found)
    {
        for(var type = reason.GetType(); type is not null; type = type.BaseType)
        {
            if(byReason.TryGetValue(type, out found!)) return true;
        }
        foreach(var type in reason.GetType().GetInterfaces())
        {
            if(byReason.TryGetValue(type, out found!)) return true;
        }
        found = default!;
        return false;
    }

    /// <summary>
    /// Animates moves for <typeparamref name="TReason"/> from a <typeparamref name="TFrom"/> zone into a
    /// <typeparamref name="TTo"/> zone as <paramref name="move"/> (<see cref="ICardSpace"/> for either end means any zone):
    /// for a reason that moves cards to or from several places (a battle's guardians and hit units, a trigger check's card
    /// to the hand or the damage zone). Checked before <see cref="Animate{TReason}"/>, in the order registered.
    /// </summary>
    public ArcDriver Animate<TReason, TFrom, TTo>(CardMove move) where TReason : IMoveReason where TFrom : ICardSpace where TTo : ICardSpace
    {
        moveAnimationsBetween.Add((typeof(TReason), typeof(TFrom), typeof(TTo), move));
        return this;
    }

    readonly List<(Type Reason, Type From, Type To, CardMove Move)> moveAnimationsBetween = [];

    private CardMove MoveFor(IMoveReason reason, ICardSpace from, ICardSpace to)
    {
        foreach(var (reasonType, fromType, toType, between) in moveAnimationsBetween)
        {
            if(reasonType.IsInstanceOfType(reason) && fromType.IsInstanceOfType(from) && toType.IsInstanceOfType(to)) return between;
        }
        if(TryFind(moveAnimations, reason, out var move)) return move;
        return to switch
        {
            Hand => CardMoves.ToHand,
            Deck => CardMoves.ToDeck,
            _ => DefaultMove,
        };
    }

    public static readonly CardMove DefaultMove = new(nameof(DefaultMove));

    /// <summary>
    /// Plays <paramref name="cue"/> when cards moved for <typeparamref name="TReason"/> from a <typeparamref name="TFrom"/>
    /// zone into a <typeparamref name="TTo"/> zone have arrived: for a reason that moves several cards in several moves
    /// (a ride: the new vanguard onto its circle, sounded; the old one into the soul, not). Checked before
    /// <see cref="Sound{TReason}"/>, in the order registered.
    /// </summary>
    public ArcDriver Sound<TReason, TFrom, TTo>(SfxCue cue) where TReason : IMoveReason where TFrom : ICardSpace where TTo : ICardSpace
    {
        moveSoundsBetween.Add((typeof(TReason), typeof(TFrom), typeof(TTo), cue));
        return this;
    }

    readonly List<(Type Reason, Type From, Type To, SfxCue Cue)> moveSoundsBetween = [];

    private bool TrySoundFor(IMoveReason reason, ICardSpace from, ICardSpace to, out SfxCue cue)
    {
        foreach(var (reasonType, fromType, toType, between) in moveSoundsBetween)
        {
            if(reasonType.IsInstanceOfType(reason) && fromType.IsInstanceOfType(from) && toType.IsInstanceOfType(to))
            {
                cue = between;
                return true;
            }
        }
        return TryFind(moveSounds, reason, out cue);
    }
    #endregion

    /// <summary>
    /// Face-down cards show <paramref name="sleeves"/>: each zone its side's (shared zones the player's), the zones in
    /// <paramref name="secondDeckZones"/> (holding a second deck's cards, e.g. Hololive's cheer deck and life) the second deck's.
    /// </summary>
    public ArcDriver UseSleeves(BoardSleeves sleeves, IEnumerable<ICardSpace>? secondDeckZones = null)
    {
        var secondDeck = new HashSet<ICardSpace>(secondDeckZones ?? [], ReferenceEqualityComparer.Instance);
        foreach(var (zone, (view, side, _)) in shown)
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
        report.ThrowIfAny();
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
            if(unshownOptional.TryGetValue(zone, out var node)) throw new InvalidOperationException(
                $"{zone.GetType().Name} is used ({moved.Reason.GetType().Name} moved {string.Join(", ", moved.Cards.Select(card => card.Name))}) but the board doesn't show it: add {node}");
        }
        var from = shown.GetValueOrDefault(moved.From);
        var to = shown.GetValueOrDefault(moved.To);
        if(from is not null) Apply(from, new ZoneCardsLeft(moved.Cards, to?.View, ZoneSnapshot.Of(moved.From)));
        if(to is not null && to.Shared is not null) ((IShowsSeveralZones)to.View).Follow(moved.To);
        if(to is not null) Apply(to, new ZoneCardsArrived(moved.Cards, from?.View, MoveFor(moved.Reason, moved.From, moved.To), ZoneSnapshot.Of(moved.To)));
        if(TrySoundFor(moved.Reason, moved.From, moved.To, out var cue))
        {
            var context = ContextFor(to?.Side ?? from?.Side ?? BoardSide.Both);
            context.Present(() => context.PlaySfx(cue));
        }
        if(TryFind(moveHolds, moved.Reason, out var hold) && hold.Seconds > 0
            && areaSides.TryGetValue(moved.PlayArea, out var mover) && hold.Sides.Includes(mover))
        {
            ContextFor(mover).Present(() => Task.Delay(TimeSpan.FromSeconds(hold.Seconds)));
        }
    }

    private void OnCardTurned(CardTurned turned)
    {
        if(shown.GetValueOrDefault(turned.Space) is { } entry)
        {
            Apply(entry, new ZoneCardTurned(turned.Card, ZoneSnapshot.Of(turned.Space)));
        }
    }

    private void OnDeckShuffled(Deck deck)
    {
        if(shown.GetValueOrDefault(deck) is { } entry)
        {
            Apply(entry, new ZoneShuffled(ZoneSnapshot.Of(deck)));
        }
    }

    // Runs inside the game's event: a view that can't show a change reports it loudly, but must never stop the game
    // (an exception here would unwind into ArC's move)
    private void Apply(Shown entry, ZoneChange change)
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
        var expected = shown.Values
            .DistinctBy(entry => entry.View, ReferenceEqualityComparer.Instance)
            .Select(entry => (entry.View, Zone: ZoneSnapshot.Of(ExpectedZone(entry))))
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

    // A view showing several zones should show the one holding cards (an empty one when none does)
    private static ICardSpace ExpectedZone(Shown entry)
        => entry.Shared?.FirstOrDefault(zone => ZoneSnapshot.Of(zone).Count > 0) ?? entry.View.Space!;

    public void Dispose()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }
    #endregion
}
