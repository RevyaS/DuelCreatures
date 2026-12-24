using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

/// <summary>
/// An ArC zone of one card. It only changes through the zone: ArcDriver binds it and passes on its changes. A prompt
/// shows a card that isn't there yet with <see cref="Preview"/>. Two scenes: CardSlot is shaped like a card (a trigger
/// zone, a spell &amp; trap zone), CardBox is a square a card can also lie sideways in (<see cref="AllowsSideways"/>), with its
/// card's stats over it (%Stats, a <see cref="CardStatsOverlay"/>; any slot's scene may have one).
/// </summary>
[Tool]
public partial class CardSlot : CardArea, IShowsSeveralZones, IBindable<ISingleSpace>
{
    public ICardSpace? Space { get; private set; }

    public event Action<ZoneSnapshot>? Presented;
    public event Action<IZoneView, CardBase?>? Clicked;
    public event Action<IZoneView, CardBase?>? LongPressed;
    public event Action<IZoneView, CardBase, DropChoice, CardBase?>? CardDropped;
    public event Action<IZoneView, GestureDetector.SwipeDirection>? Swiped;
    public event Action<IZoneView, AimStep, Vector2>? Aiming;

    /// <summary>Whether its card may lie sideways: only where its scene has room for one (CardBox); elsewhere it's an error.</summary>
    [Export] public bool AllowsSideways { get; set; }

    [Export] public Color HighlightColor { get; set { field = value; RenderHighlights(); } } = new(1f, 0.85f, 0.2f);
    [Export] public float HighlightWidth { get; set { field = value; RenderHighlights(); } } = 4;
    [Export] public Color CardHighlightColor { get; set { field = value; RenderHighlights(); } } = new(1f, 0.85f, 0.2f);
    /// <summary>The block over the slot while a drag would be let go on it (SetTargeted).</summary>
    [Export] public Color TargetColor { get; set { field = value; RenderHighlights(); } } = new(1f, 0.85f, 0.2f, 0.45f);
    /// <summary>Editor only: shows the colours above, the zone highlighted and targeted, with the outline of a highlighted card.</summary>
    [Export] public bool PreviewHighlights { get; set { field = value; RenderHighlights(); } }
    /// <summary>How far and how fast a flick must be to count as a swipe (GestureDetector).</summary>
    [Export] public float SwipeDistance { get; set; } = 60;
    [Export] public float SwipeMaxTime { get; set; } = 0.35f;

    ReferenceRect? highlight;
    ColorRect? targetBlock;
    SelectionBadge? pickNumber;
    Func<CardBase, bool>? highlightedCards;
    GestureDetector? gestures;
    DropChoicesOverlay? drops;
    // Which cards a drag from the slot moves out (SetDraggable), and whether drags aim (SetGestures)
    Func<CardBase, bool>? draggableCards;
    bool aims;
    // The card a drag from the slot is moving, until it ends
    Card? movingCard;

    private void RenderHighlights()
    {
        if(EditorSample.Shows(this)) ZoneLookPreview.Render(this, PreviewHighlights, HighlightColor, HighlightWidth, CardHighlightColor, CardScale, TargetColor);
    }

    public override void _Ready()
    {
        base._Ready();
        RenderHighlights();
        if(Engine.IsEditorHint()) return;
        highlight = ZoneInput.AddHighlight(this, HighlightColor, HighlightWidth);
        ZoneInput.PassClicksToZone(this);

        // The slot takes every press (its card only shows): a tap, a swipe, or a drag from it
        gestures = new GestureDetector
        {
            Name = "Gestures",
            Swipes = false,
            HorizontalSwipes = true,
            VerticalSwipes = false,
            Drags = false,
            ScrollsParent = false,
            SwipeDistance = SwipeDistance,
            SwipeMaxTime = SwipeMaxTime,
        };
        AddChild(gestures);
        gestures.Tapped += () => Clicked?.Invoke(this, Container.CurrentCard?.CurrentCard);
        gestures.LongPressed += () => LongPressed?.Invoke(this, Container.CurrentCard?.CurrentCard);
        gestures.Swiped += direction => Swiped?.Invoke(this, direction);
        gestures.DragStarted += OnDragStarted;
        gestures.DragMoved += position =>
        {
            if(movingCard is not null) CardDrag.Move(position);
            else Aiming?.Invoke(this, AimStep.Move, position);
        };
        gestures.DragEnded += position =>
        {
            if(movingCard is not null) EndMove(() => CardDrag.End(position));
            else Aiming?.Invoke(this, AimStep.End, position);
        };
        gestures.DragCancelled += () =>
        {
            if(movingCard is not null) EndMove(CardDrag.Cancel);
            else Aiming?.Invoke(this, AimStep.Cancel, GetGlobalMousePosition());
        };
    }

    // A drag from the slot moves its card out when it may be dragged (e.g. a unit to another circle), else it aims
    private void OnDragStarted(Vector2 position)
    {
        if(Container.CurrentCard is { CurrentCard: { } card } node && draggableCards?.Invoke(card) == true)
        {
            movingCard = node;
            CardDrag.Begin(node, position);
            return;
        }
        if(aims) Aiming?.Invoke(this, AimStep.Start, position);
        else gestures?.Cancel();
    }

    private void EndMove(Action end)
    {
        movingCard = null;
        end();
    }

    /// <summary>Shows the marks its scene has for it (%TargetMark, e.g. a unit circle's arrows), or else a block over the slot.</summary>
    public void SetTargeted(bool targeted)
    {
        if(GetNodeOrNull<Control>("%TargetMark") is { } mark) mark.Visible = targeted;
        else ZoneInput.ShowTargetBlock(this, ref targetBlock, TargetColor, targeted);
    }

    /// <summary>How far a lifted card rises, as a ratio of its height (SetLifted).</summary>
    [Export] public float LiftHeight { get; set; } = 0.06f;
    /// <summary>How much a lifted card grows.</summary>
    [Export] public float LiftScale { get; set; } = 1.06f;
    /// <summary>Seconds to lift or set down.</summary>
    [Export] public float LiftTime { get; set; } = 0.15f;

    Tween? lifting;

    // The card's face (its Border) rises and grows; the card node itself stays where the slot puts it
    public void SetLifted(bool lifted)
    {
        if(Container.CurrentCard?.GetNodeOrNull<Control>("Border") is not { } face) return;
        face.PivotOffset = face.Size / 2;
        lifting?.Kill();
        lifting = face.CreateTween().SetParallel();
        lifting.TweenProperty(face, "position:y", lifted ? -face.Size.Y * LiftHeight : 0f, LiftTime);
        lifting.TweenProperty(face, "scale", Vector2.One * (lifted ? LiftScale : 1f), LiftTime);
    }

    CardStatsOverlay? Stats => GetNodeOrNull<CardStatsOverlay>($"%{nameof(Stats)}");

    // For when its card comes back after a preview stood in for it
    (CardBase Card, IReadOnlyList<StatReading> Stats)? lastStats;

    /// <summary>Whether its scene shows its card's stats beside the card.</summary>
    public bool ShowsStats => Stats is not null;

    /// <summary>
    /// Shows <paramref name="card"/>'s stats on the slot instead of on it, while it's face up; until then the card has its own.
    /// Nothing when the card isn't here any more, or the slot shows none.
    /// </summary>
    public Task ShowStats(CardBase card, IReadOnlyList<StatReading> stats, PresentationContext? presentation)
    {
        if(Stats is not { } overlay || stats.Count == 0) return Task.CompletedTask;
        lastStats = (card, stats);
        if(FindCardNode(card) is not { } node) return Task.CompletedTask;
        // A new card's stats show at once: they aren't the last card's changing
        if(node.ShowsStats) overlay.Clear();
        node.ShowsStats = false;
        overlay.Visible = node.IsFront;
        return overlay.Show(stats, presentation);
    }

    public void SetPickNumber(int? number)
        => ZoneInput.ShowPickNumber(this, ref pickNumber, number);

    public void UseSleeve(DuelCreatures.Data.SleeveInfo sleeve)
    {
        Sleeve = sleeve;
        Container.SetSleeveInfo(sleeve);
    }

    public DuelCreatures.Data.SleeveInfo? Sleeve { get; private set; }

    public void SetGestures(bool swipes, bool aims)
    {
        this.aims = aims;
        if(gestures is null) return;
        gestures.Swipes = swipes;
        UpdateDrags();
    }

    /// <summary>
    /// A drag from the slot moves its card out when <paramref name="cards"/> accepts it (e.g. a rear-guard to the
    /// opposite circle), shown as the card following the pointer; dropping it is the target's CardDropped. Let go
    /// anywhere else, it stays. Takes precedence over aiming for the cards it accepts.
    /// </summary>
    public void SetDraggable(Func<CardBase, bool>? cards)
    {
        draggableCards = cards;
        UpdateDrags();
    }

    private void UpdateDrags()
    {
        if(gestures is not null) gestures.Drags = aims || draggableCards is not null;
    }

    public void Follow(ICardSpace zone) => Space = zone as ISingleSpace
        ?? throw new ArgumentException($"{Name} shows one-card zones, not a {zone.GetType().Name}", nameof(zone));

    public void Resync()
    {
        if(Space is ISingleSpace space) Bind(space);
    }

    public void OfferDrop(DropOffer? offer)
    {
        if(offer is null && drops is null) return;
        if(drops is null)
        {
            drops = DropChoicesOverlay.For(this);
            drops.Dropped += (card, choice, onto) => CardDropped?.Invoke(this, card, choice, onto);
        }
        drops.Offer(offer);
    }

    public void SetHighlight(bool zone, Func<CardBase, bool>? cards)
    {
        if(highlight is not null) highlight.Visible = zone;
        highlightedCards = cards;
        OutlineCard();
    }

    private void OutlineCard()
    {
        if(Container.CurrentCard is { CurrentCard: { } card } node)
        {
            node.Outline = highlightedCards?.Invoke(card) == true ? CardHighlightColor : null;
        }
    }

    public void Bind(ISingleSpace space)
    {
        Space = space;
        var snapshot = ZoneSnapshot.Of(space);
        EnsureFits(snapshot);
        Render(snapshot);
    }

    /// <summary>
    /// Shows <paramref name="placed"/> face up instead of the zone's card, to preview an answer; the zone itself doesn't
    /// change. Until <see cref="Resync"/>.
    /// </summary>
    public void Preview(CardBase placed) => Render(new([ new(placed, Facing.UP) ], Orientation.VERTICAL));

    public ZoneSnapshot Displayed => Container.CurrentCard is { CurrentCard: { } card } node
        ? new([ new(card, node.IsFront ? Facing.UP : Facing.DOWN) ], Container.CardOrientation)
        : new([], Container.CardOrientation);

    public void Apply(ZoneChange change, PresentationContext? presentation)
    {
        EnsureFits(change.After);
        switch(change)
        {
            case ZoneCardsArrived arrived:
                if(arrived.Cards.Count != 1) throw new InvalidOperationException($"{Name} shows one card, {arrived.Cards.Count} arrived");
                var card = ZonePresentation.Find(change.After, arrived.Cards[0]);
                presentation.PresentArrival(card.Card, arrived.Move, this, arrived.From, () => Render(change.After), card.IsFaceUp);
                break;

            case ZoneCardsLeft left:
                presentation.Present(() =>
                {
                    foreach(var leaving in left.Cards) presentation.Leaving(leaving, this);
                    Render(change.After);
                });
                break;

            case ZoneCardTurned turned:
                var after = ZonePresentation.Find(change.After, turned.Card);
                presentation.Present(async () =>
                {
                    if(FindCardNode(turned.Card) is { } node)
                    {
                        await ZonePresentation.Flip(presentation, node, after.IsFaceUp);
                    }
                    Render(change.After);
                });
                break;

            default:
                throw new NotSupportedException($"{Name} can't show a {change.GetType().Name}");
        }
        presentation.Present(() => Presented?.Invoke(change.After));
    }

    // Shows the snapshot's card as it is, keeping the node already showing it
    private void Render(ZoneSnapshot snapshot)
    {
        if(snapshot.Top is not { } top)
        {
            ClearCard();
            Stats?.Clear();
            return;
        }
        if(FindCardNode(top.Card) is { } node)
        {
            node.IsFront = top.IsFaceUp;
        }
        else
        {
            AddCard(ZonePresentation.CreateNode(top));
            Stats?.Clear();
            if(lastStats is { } last && last.Card.IsSame(top.Card)) _ = ShowStats(last.Card, last.Stats, null);
        }
        if(Stats is { } overlay) overlay.Visible = top.IsFaceUp;
        Container.ChangeOrientation(snapshot.Orientation ?? Orientation.VERTICAL);
        OutlineCard();
    }

    private void EnsureFits(ZoneSnapshot snapshot)
    {
        if(AllowsSideways || snapshot.Count == 0 || snapshot.Orientation != Orientation.HORIZONTAL) return;
        throw new InvalidOperationException(
            $"{GetPath()} has no room for a card lying sideways ({snapshot.Cards.First().Card.Name}): show this zone with the CardBox scene ({nameof(AllowsSideways)})");
    }
}
