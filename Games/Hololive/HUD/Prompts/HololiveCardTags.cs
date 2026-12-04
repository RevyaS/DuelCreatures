using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// Hololive's card tags (HololiveCardTags.tres): one per place a card offered to pick can be in. <see cref="For"/> finds
/// the place holding a card in a play area and gives its tag; a cheer, support or bloomed-over member under a member is
/// <see cref="Attached"/>.
/// </summary>
[GlobalClass]
public partial class HololiveCardTags : CardIndicators
{
    [Export] public CardTag Hand { get; set; } = null!;
    /// <summary>The deck, also its top cards being looked at.</summary>
    [Export] public CardTag Deck { get; set; } = null!;
    [Export] public CardTag CheerDeck { get; set; } = null!;
    [Export] public CardTag Archive { get; set; } = null!;
    [Export] public CardTag HoloPower { get; set; } = null!;
    [Export] public CardTag Life { get; set; } = null!;
    [Export] public CardTag Oshi { get; set; } = null!;
    [Export] public CardTag Center { get; set; } = null!;
    [Export] public CardTag Collab { get; set; } = null!;
    [Export] public CardTag Back { get; set; } = null!;
    /// <summary>Attached to a member on the stage (cheers, supports, the members it bloomed from).</summary>
    [Export] public CardTag Attached { get; set; } = null!;

    /// <summary>The tag of the place in <paramref name="area"/> holding <paramref name="card"/>, or null when none of its places does.</summary>
    public CardTag? For(CardBase card, HololivePlayArea area)
    {
        EnsureComplete();
        var zone = area.Zones.FirstOrDefault(zone => zone is ICardSource source && source.Holds(card));
        if(zone is not null) return For(zone, area);
        return area.AttachedZones.Any(attached => Refs.Has(attached.Cards, card)) ? Attached : null;
    }

    private CardTag? For(ICardSpace zone, HololivePlayArea area) => zone switch
    {
        _ when ReferenceEquals(zone, area.Hand) => Hand,
        _ when ReferenceEquals(zone, area.Deck) => Deck,
        _ when ReferenceEquals(zone, area.CheerDeck) => CheerDeck,
        _ when ReferenceEquals(zone, area.Archive) => Archive,
        _ when ReferenceEquals(zone, area.HoloPower) => HoloPower,
        _ when ReferenceEquals(zone, area.Life) => Life,
        _ when ReferenceEquals(zone, area.Oshi) => Oshi,
        _ when ReferenceEquals(zone, area.Center) => Center,
        _ when ReferenceEquals(zone, area.Collab) => Collab,
        _ when ReferenceEquals(zone, area.Back) => Back,
        _ => throw new System.NotSupportedException($"{nameof(HololiveCardTags)} {ResourcePath} has no tag for a {zone.GetType().Name}"),
    };
}
