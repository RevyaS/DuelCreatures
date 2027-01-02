using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;

/// <summary>
/// A node showing one zone of a game. Binding (IBindable of the zone kinds it can show) gives it its zone and shows its
/// content; afterwards it only changes through <see cref="Apply"/>. The zone scenes: CardSlot and CardBox (one card, both a CardSlot),
/// ZoneView (several, in a line) and StackZone (a pile).
/// </summary>
public interface IZoneView : ICardLocation
{
    /// <summary>The zone it shows; null until bound.</summary>
    ICardSpace? Space { get; }

    /// <summary>Its cards show their backs, whatever their own facing (a deck, the opponent's hand); only its owner may look at them.</summary>
    bool HideCards => false;

    /// <summary>
    /// Whether the game hides its cards from the player: ArcDriver says so when it binds the zone, from ArC's IHiddenZone
    /// and IPrivateZone. A view may still show them, to debug (AlwaysShowCards on ZoneView and StackZone).
    /// </summary>
    void SetHidden(bool hidden) => throw new NotSupportedException($"{GetType().Name} can't hide its cards");

    /// <summary>Pressing it lists its cards, instead of showing the pressed card's details.</summary>
    bool Inspectable => false;

    /// <summary>How many cards it has room for; null without a limit. ArcDriver reports a zone holding more.</summary>
    int? Capacity => null;

    /// <summary>Shows <paramref name="change"/>: animated through <paramref name="presentation"/>, or at once without one.</summary>
    void Apply(ZoneChange change, PresentationContext? presentation);

    /// <summary>What it shows now, for <see cref="ZoneDesync"/>.</summary>
    ZoneSnapshot Displayed { get; }

    /// <summary>Raised once a change was shown, with the content after it (e.g. for a zone's extensions to refresh).</summary>
    event Action<ZoneSnapshot>? Presented;

    /// <summary>
    /// The player clicked a card it shows (the card), or the zone itself (null). Raised for face-down cards too: what may
    /// be seen of them is decided by whoever listens (ArcDriver only inspects cards their viewer may see).
    /// </summary>
    event Action<IZoneView, CardBase?>? Clicked;

    /// <summary>
    /// Shows what the player can click now: the zone itself (<paramref name="zone"/>) and the cards
    /// <paramref name="cards"/> accepts (none when null). Set by input scopes, cleared when they end.
    /// </summary>
    void SetHighlight(bool zone, Func<CardBase, bool>? cards);

    /// <summary>Takes dropped cards as <paramref name="offer"/> says, split into its choices while one hovers (none when null).</summary>
    void OfferDrop(DropOffer? offer);

    /// <summary>A card was dropped on it, on <see cref="DropChoice"/>'s region (see <see cref="OfferDrop"/>), onto one of its cards when it tells which (else null).</summary>
    event Action<IZoneView, CardBase, DropChoice, CardBase?>? CardDropped;

    /// <summary>The player long pressed a card it shows (the card), or the zone itself (null).</summary>
    event Action<IZoneView, CardBase?>? LongPressed;

    /// <summary>
    /// Shows its zone as it is now, dropping whatever a prompt staged on it to preview an answer (e.g. guards placed
    /// on the guardian circle before they're confirmed). Only while nothing is being presented.
    /// </summary>
    void Resync();

    /// <summary>The sleeve its face-down cards show (its side's, ArcDriver.UseSleeves).</summary>
    void UseSleeve(DuelCreatures.Data.SleeveInfo sleeve);

    /// <summary>The sleeve it was given (<see cref="UseSleeve"/>), e.g. for a card flying in or out face down; null before.</summary>
    DuelCreatures.Data.SleeveInfo? Sleeve { get; }

    /// <summary>
    /// Shows <paramref name="number"/> on it (which pick it was, e.g. the 1st of 2 Xyz materials), or nothing when null.
    /// Zones that are never picked several at a time show nothing.
    /// </summary>
    void SetPickNumber(int? number) {}

    /// <summary>
    /// Tags <paramref name="card"/>, one of its cards, with <paramref name="text"/> (e.g. the one selected, not confirmed
    /// yet), or nothing when null. Zones whose cards are never selected on the field show nothing.
    /// </summary>
    void SetSelected(CardBase? card, string text) {}

    /// <summary>
    /// Shows it's the target a drag would be let go on (e.g. the unit an attack would hit), while that drag lasts. Zones
    /// that are never aimed at show nothing.
    /// </summary>
    void SetTargeted(bool targeted) {}

    /// <summary>
    /// Shows its card lifted off the board (e.g. a monster that can still attack this battle phase), or set down again.
    /// Zones whose cards never attack show nothing.
    /// </summary>
    void SetLifted(bool lifted) {}
}

/// <summary>A zone view whose cards can be dragged out of it: a CardSlot or a ZoneView, not a pile.</summary>
public interface IDragsCards : IZoneView
{
    /// <summary>The cards <paramref name="cards"/> accepts can be dragged out of it (none when null).</summary>
    void SetDraggable(Func<CardBase, bool>? cards);
}

/// <summary>
/// A zone view of several cards that input tells apart (a ZoneView): each can be aimed from, aimed at and lifted by itself,
/// and a drag can pick up several.
/// </summary>
public interface ITellsCardsApart : IDragsCards, ICardsUnderPointer
{
    /// <summary>While its cards can be dragged: the drag also picks up the draggable cards it passes over.</summary>
    void SetGathers(bool gathers);

    /// <summary>A drag from the cards <paramref name="cards"/> accepts aims (none when null).</summary>
    void SetAiming(Func<CardBase, bool>? cards);

    /// <summary>Shows that <paramref name="card"/> is the target a drag would be let go on, or none when null.</summary>
    void SetTargeted(CardBase? card);

    /// <summary>Lifts the cards <paramref name="cards"/> accepts off the board, and sets the others down (all when null).</summary>
    void SetLifted(Func<CardBase, bool>? cards);

    /// <summary>A drag from a card (<see cref="SetAiming"/>) started, moved, ended or was cancelled, at the global pointer position.</summary>
    event Action<IZoneView, CardBase, AimStep, Godot.Vector2>? CardAiming;
}

/// <summary>A zone view that can be swiped and aimed from: only a zone of one card (CardSlot).</summary>
public interface ITakesGestures : IZoneView
{
    /// <summary>Whether it reports swipes, and drags from it (aims).</summary>
    void SetGestures(bool swipes, bool aims);

    /// <summary>It was swiped.</summary>
    event Action<IZoneView, GestureDetector.SwipeDirection>? Swiped;

    /// <summary>A drag from it started, moved, ended or was cancelled, at the global pointer position.</summary>
    event Action<IZoneView, AimStep, Godot.Vector2>? Aiming;
}

/// <summary>
/// Finds zones showing something other than their zone holds. Only meaningful once the game settled and every change
/// was presented (the game runs ahead of what is shown).
/// </summary>
public static class ZoneDesync
{
    public static IReadOnlyList<string> Find(IEnumerable<IZoneView> views) => views
        .Select(view => (view, mismatch: Describe(view)))
        .Where(found => found.mismatch is not null)
        .Select(found => $"{NameOf(found.view)}: {found.mismatch}")
        .ToList();

    /// <summary>How <paramref name="view"/>'s display differs from its zone now, or null when it matches.</summary>
    public static string? Describe(IZoneView view) => view.Space is null ? "not bound" : Describe(view, ZoneSnapshot.Of(view.Space));

    /// <summary>
    /// How <paramref name="view"/>'s display differs from <paramref name="zone"/> (its zone's content at some moment,
    /// e.g. when the game settled), or null when it matches.
    /// </summary>
    public static string? Describe(IZoneView view, ZoneSnapshot zone)
    {
        var expected = view is IShowsPartOfZone partial ? partial.VisiblePart(zone) : zone;
        var shown = view.Displayed;

        if(view is IShowsPartOfZone { ShownTotal: { } total } && total != zone.Count)
        {
            return $"counts {total} card(s), the zone holds {zone.Count}";
        }
        if(shown.Count != expected.Count) return $"shows {shown.Count} card(s), the zone holds {expected.Count}";
        for(int i = 0; i < expected.Count; i++)
        {
            if(!shown.Cards[i].Card.IsSame(expected.Cards[i].Card)) return $"card {i + 1} is {shown.Cards[i].Card.Name}, the zone has {expected.Cards[i].Card.Name}";
            if(shown.Cards[i].Facing != expected.Cards[i].Facing) return $"{expected.Cards[i].Card.Name} is shown face-{Lower(shown.Cards[i].Facing)}, it is face-{Lower(expected.Cards[i].Facing)}";
            if(shown.Cards[i].Orientation != expected.Cards[i].Orientation) return $"{expected.Cards[i].Card.Name} is shown {Lower(shown.Cards[i].Orientation)}, it is {Lower(expected.Cards[i].Orientation)}";
        }
        // An empty zone may keep its last orientation; only a card's is shown
        if(expected.Count > 0 && expected.Orientation is { } orientation && shown.Orientation != orientation) return $"shown {Lower(shown.Orientation)}, the zone is {Lower(orientation)}";
        return null;
    }

    public static string NameOf(IZoneView view) => view is Godot.Node node ? node.GetPath() : view.GetType().Name;
    static string Lower<T>(T value) => value?.ToString()?.ToLowerInvariant() ?? "unknown";
}

/// <summary>
/// A zone view that shows only part of its zone, or shows it differently (a pile showing its top card, a hand shown
/// face-down): what it should show of <paramref name="zone"/>, for <see cref="ZoneDesync"/>.
/// </summary>
public interface IShowsPartOfZone
{
    ZoneSnapshot VisiblePart(ZoneSnapshot zone);

    /// <summary>How many cards it says the zone holds (a pile's count), when it shows one; checked against the zone.</summary>
    int? ShownTotal { get; }
}

/// <summary>
/// A zone view that can show several zones holding a card one at a time (<see cref="ArcDriver.BindShared"/>): ArcDriver
/// tells it which zone a card arrived in, so <see cref="IZoneView.Space"/> is the zone it shows now.
/// </summary>
public interface IShowsSeveralZones : IZoneView
{
    void Follow(ICardSpace zone);
}
