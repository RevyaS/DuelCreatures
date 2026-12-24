using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;

/// <summary>
/// Keeps every slot on the board that can (<see cref="CardStatsOverlay"/>) showing its card's stats, as the game lists
/// them (GamePresentation.FieldStats). Effects change stats without an event of their own, so they're read each time the game
/// settles, and after each move for the card that arrived.
/// </summary>
public sealed class CardStatsInPlay : IDisposable
{
    private sealed record Reading(CardSlot Slot, CardBase Card, IReadOnlyList<StatReading> Stats);

    readonly IReadOnlyList<FieldStat> stats;
    readonly IReadOnlyList<CardSlot> slots;
    readonly PresentationContext presentation;
    readonly SettledReading reading;
    readonly IDisposable moves;

    /// <summary>Create it once <paramref name="driver"/> started: a move is shown before the stats read after it.</summary>
    public CardStatsInPlay(EventBus eventBus, ArcDriver driver, IReadOnlyList<FieldStat> stats)
    {
        this.stats = stats;
        slots = driver.Views.OfType<CardSlot>().Where(slot => slot.ShowsStats).ToList();
        presentation = driver.ContextFor(BoardSide.Both);
        reading = SettledReading.Of(eventBus, presentation, Read, Show);
        moves = eventBus.Subscribe<CardsMovedEvent>(_ => reading.Read());
        reading.Read();
    }

    private List<Reading> Read()
        => (from slot in slots
            where slot.Space is IFieldSpace
            from card in ((IFieldSpace)slot.Space!).CardsInPlay
            select new Reading(slot, card.Card, StatsOf(card, stats))).ToList();

    /// <summary>What <paramref name="card"/> shows of <paramref name="stats"/>, without those it doesn't have.</summary>
    public static IReadOnlyList<StatReading> StatsOf(CardInPlay card, IEnumerable<FieldStat> stats)
        => stats.SelectMany(stat => stat.Read(card)).ToList();

    private Task Show(List<Reading> readings) => Task.WhenAll(readings.Select(read => read.Slot.ShowStats(read.Card, read.Stats, presentation)));

    public void Dispose()
    {
        moves.Dispose();
        reading.Dispose();
    }
}
