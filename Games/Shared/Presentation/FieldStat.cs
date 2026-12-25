using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Stats;
using Godot;

/// <summary>
/// Where a stat shows on the slot of a card in play (<see cref="CardStatsOverlay"/>), as seen on the screen: in the footer, at the
/// footer's own corners, or at the slot's.
/// </summary>
public enum StatPlace { Footer, FooterTopLeft, FooterBottomLeft, TopLeft, TopRight, CenterRight, BottomRight }

/// <summary>What a slot shows of one stat of its card in play (<see cref="CardStatsOverlay"/>).</summary>
public abstract record StatReading
{
    public StatPlace Place { get; init; } = StatPlace.Footer;

    /// <summary>
    /// How much of it sticks out of its corner, sideways and up or down, as a ratio of its size: 0 inside, 0.5 its middle on
    /// the edge. Not for the footer.
    /// </summary>
    public Vector2 Overflow { get; init; }

    /// <summary>A number with every effect on it, coloured when it isn't the <paramref name="Printed"/> one.</summary>
    public sealed record Number(int Value, int Printed, string Prefix = "") : StatReading
    {
        /// <summary>A picture (res:// path) before it, as high as the text, e.g. a star; null: none.</summary>
        public string? Icon { get; init; }
    }

    /// <summary>Something printed that effects don't change.</summary>
    public sealed record Text(string Value) : StatReading;

    /// <summary>A picture (res:// path), e.g. a grade.</summary>
    public sealed record Icon(string Path) : StatReading;

    /// <summary>How many there are of what a picture (res:// path) shows, e.g. cheers of a colour.</summary>
    public sealed record Count(string Path, int Value) : StatReading;

    /// <summary>A number a scene of its own shows (res:// path, its root an <see cref="IStatBadge"/>), sized as on a card.</summary>
    public sealed record Badge(string Scene, int Value) : StatReading;
}

/// <summary>A badge with an animation of its own for a change (e.g. damage dropping onto it).</summary>
public interface IStatBadge
{
    /// <summary>Shows <paramref name="value"/>; with <paramref name="animate"/>, changing to it from the last one.</summary>
    void Show(int value, bool animate);
}

/// <summary>
/// One stat a game shows on the slots of its cards in play, in the order listed (GamePresentation.FieldStats).
/// <see cref="Read"/> gives what to show for a card: nothing when that card has no such stat (e.g. a Link Monster's DEF).
/// </summary>
public sealed record FieldStat(Func<CardInPlay, IEnumerable<StatReading>> Read)
{
    /// <summary>One of ArC's stats, with every effect on it.</summary>
    public static FieldStat Of(Stat<int> stat, string prefix = "") => new(card => card.Stats.Has(stat)
        ? [ new StatReading.Number(StatService.ValueOf(card, stat), card.Stats.Printed(stat), prefix) ]
        : []);

    /// <summary>One of ArC's stats, with every effect on it, after a picture (res:// path).</summary>
    public static FieldStat WithIcon(Stat<int> stat, string path) => new(card
        => Of(stat).Read(card).Select(reading => reading is StatReading.Number number ? number with { Icon = path } : reading));

    /// <summary>A text the card prints; null: it has none.</summary>
    public static FieldStat Text(Func<CardBase, string?> text) => new(card => text(card.Card) is { } value ? [ new StatReading.Text(value) ] : []);

    /// <summary>A picture for the card (res:// path); null: it has none.</summary>
    public static FieldStat Icon(Func<CardBase, string?> path) => new(card => path(card.Card) is { } found ? [ new StatReading.Icon(found) ] : []);

    /// <summary>One of ArC's stats, as that many of a picture (res:// path).</summary>
    public static FieldStat Icons(Stat<int> stat, string path) => new(card => card.Stats.Has(stat)
        ? Enumerable.Repeat(new StatReading.Icon(path), Math.Max(0, StatService.ValueOf(card, stat)))
        : []);

    /// <summary>One of ArC's stats, shown by a badge scene, only while it's at least <paramref name="from"/>.</summary>
    public static FieldStat Badge(Stat<int> stat, string scene, int from = int.MinValue) => new(card
        => card.Stats.Has(stat) && StatService.ValueOf(card, stat) is var value && value >= from ? [ new StatReading.Badge(scene, value) ] : []);

    /// <summary>A printed number, shown by a badge scene; null: the card has none.</summary>
    public static FieldStat Badge(Func<CardBase, int?> number, string scene) => new(card => number(card.Card) is { } value ? [ new StatReading.Badge(scene, value) ] : []);

    /// <summary>The same stat at <paramref name="place"/> instead of in the footer, sticking out by <paramref name="overflow"/> (<see cref="StatReading.Overflow"/>).</summary>
    public FieldStat At(StatPlace place, float overflow = 0) => At(place, new Vector2(overflow, overflow));

    /// <summary>The same stat at <paramref name="place"/>, sticking out differently sideways and up or down.</summary>
    public FieldStat At(StatPlace place, Vector2 overflow) => new(card => Read(card).Select(stat => stat with { Place = place, Overflow = overflow }));

    /// <summary>The same stat, only on the cards <paramref name="shows"/> accepts.</summary>
    public FieldStat Where(Func<CardBase, bool> shows) => new(card => shows(card.Card) ? Read(card) : []);
}
