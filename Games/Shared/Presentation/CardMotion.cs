using System;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

// The generic "card goes from A to B" animation. A zone only says where the card
// arrives and how to place it; where it came from is looked up (CardSightings).
public static class CardMotion
{
    // `place` puts the real card at `destination`; a copy then flies in from where the
    // card was last seen, or from `fallbackSource` (e.g. the deck for a draw)
    public static void PresentArrival(this PresentationContext? context, CardBase card, CardMove move,
        ICardLocation destination, ICardLocation? fallbackSource, Action place, bool? faceUp = null)
    {
        context.PresentArrival(card, _ => move, destination, fallbackSource, place, faceUp);
    }

    // Same, picking the move (and so its timing) from where the card comes from
    public static void PresentArrival(this PresentationContext? context, CardBase card, Func<ICardLocation?, CardMove> pickMove,
        ICardLocation destination, ICardLocation? fallbackSource, Action place, bool? faceUp = null)
    {
        if(context is null)
        {
            place();
            return;
        }
        context.Present(() => ArriveAsync(context, card, pickMove, destination, fallbackSource, place, faceUp));
    }

    // For use inside a step that's already playing (no extra queueing)
    public static Task ArriveAsync(this PresentationContext context, CardBase card, CardMove move,
        ICardLocation destination, ICardLocation? fallbackSource, Action place, bool? faceUp = null)
    {
        return ArriveAsync(context, card, _ => move, destination, fallbackSource, place, faceUp);
    }

    // Call inside a removal step, right before a location removes its node for `card`
    public static void Leaving(this PresentationContext? context, CardBase card, ICardLocation location)
    {
        context?.Presenter.Sightings.Leaving(card, location);
    }

    private static async Task ArriveAsync(PresentationContext context, CardBase card, Func<ICardLocation?, CardMove> pickMove,
        ICardLocation destination, ICardLocation? fallbackSource, Action place, bool? faceUp)
    {
        var presenter = context.Presenter;
        var sightings = presenter.Sightings;
        var lastLocation = sightings.LastLocation(card);
        // Held up somewhere outside its zone (e.g. while activated from the hand): it leaves from there
        var parkedAt = sightings.Unpark(card);

        // A node still showing the card wins (e.g. a guard still in the guard zone),
        // then where it was last seen, then the fallback's slot
        var sourceNode = lastLocation?.FindCardNode(card) ?? fallbackSource?.FindCardNode(card);
        Transform2D? from = parkedAt
            ?? sourceNode?.GetGlobalTransform()
            ?? sightings.LastTransform(card)
            ?? fallbackSource?.GetCardTransform(card);
        var droppedByPlayer = sightings.WasDroppedByPlayer(card) && fallbackSource?.FindCardNode(card) is null;
        var source = lastLocation ?? fallbackSource;

        place();
        sightings.Arrived(card, destination);

        var flights = presenter.Flights;
        if(flights is null || from is null || droppedByPlayer || !Presenter.Animates(context.Side)) return;
        // Already there (e.g. a ridden vanguard going into the soul under the new one)
        if(ReferenceEquals(source, destination) && sourceNode is null) return;

        var node = destination.FindCardNode(card);
        SetHidden(node, true);
        SetHidden(sourceNode, true);

        var move = pickMove(source);
        var transition = PresentationConfig.TimingOf(move);
        // A pile shows only its top card, so a card arriving under it (or leaving from under it) has no node: the
        // zones' own sleeve, so a face-down flight shows the side's sleeve, not the default one
        var zoneSleeve = (destination as IZoneView)?.Sleeve ?? (source as IZoneView)?.Sleeve;
        var path = presenter.PathOf(move);
        var startsFaceUp = source is not (CardLineDynamicBound { HideCards: true } or StackZone { HideCards: true } or CardLineStaticBound { HideCards: true });
        var flight = Fly(flights, card, from.Value, destination, node, sourceNode, transition, faceUp, zoneSleeve,
            path is null ? null : copy => path(new CardFlight(card, copy, from.Value,
                () => IsAlive(node) ? node!.GetGlobalTransform() : destination.GetCardTransform(card), transition, startsFaceUp, context, flights)));

        // Staggered moves overlap: start the next one after the stagger, the queue
        // still waits for every flight before it counts as idle
        if(transition.Stagger > 0)
        {
            presenter.Track(flight);
            await flights.Wait(transition.Stagger);
        }
        else
        {
            await flight;
        }
    }

    private static async Task Fly(CardFlightLayer flights, CardBase card, Transform2D from, ICardLocation destination,
        Card? node, Card? sourceNode, Transition transition, bool? faceUp, SleeveInfo? zoneSleeve, Func<Card, Task>? path)
    {
        var isFront = faceUp ?? (IsAlive(node) ? node!.IsFront : true);
        SleeveInfo? sleeve = (IsAlive(node) ? node!.SleeveInfo : null) ?? (IsAlive(sourceNode) ? sourceNode!.SleeveInfo : null) ?? zoneSleeve;

        await flights.Fly(card, from,
            () => IsAlive(node) ? node!.GetGlobalTransform() : destination.GetCardTransform(card),
            transition, isFront, sleeve, path);

        SetHidden(node, false);
        SetHidden(sourceNode, false);
    }

    private static void SetHidden(Card? node, bool hidden)
    {
        if(IsAlive(node))
        {
            node!.Modulate = hidden ? Colors.Transparent : Colors.White;
        }
    }

    private static bool IsAlive(Card? node) => node is not null && GodotObject.IsInstanceValid(node) && !node.IsQueuedForDeletion();
}
