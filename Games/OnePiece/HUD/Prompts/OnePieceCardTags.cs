using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using Godot;

/// <summary>
/// One Piece's card tags (OnePieceCardTags.tres): one per place a card offered to pick can be in, and one for a role. <see cref="For"/> finds
/// the place holding a card in a play area and gives its tag.
/// </summary>
[GlobalClass]
public partial class OnePieceCardTags : CardIndicators
{
    [Export] public CardTag Hand { get; set; } = null!;
    /// <summary>The deck, also its top cards being looked at.</summary>
    [Export] public CardTag Deck { get; set; } = null!;
    [Export] public CardTag Trash { get; set; } = null!;
    [Export] public CardTag Life { get; set; } = null!;
    [Export] public CardTag Leader { get; set; } = null!;
    [Export] public CardTag Character { get; set; } = null!;
    [Export] public CardTag Stage { get; set; } = null!;
    /// <summary>In the cost area.</summary>
    [Export] public CardTag DonArea { get; set; } = null!;
    [Export] public CardTag DonDeck { get; set; } = null!;
    /// <summary>A DON!! given to the Leader or a Character.</summary>
    [Export] public CardTag Given { get; set; } = null!;
    /// <summary>Being resolved (an event, a trigger).</summary>
    [Export] public CardTag Resolution { get; set; } = null!;
    /// <summary>A [Counter] event on the counter screen: how it's used.</summary>
    [Export] public CardTag CounterEvent { get; set; } = null!;

    /// <summary>The tag of the place in <paramref name="area"/> holding <paramref name="card"/>, or null when none of its places does.</summary>
    public CardTag? For(CardBase card, OnePiecePlayArea area)
    {
        EnsureComplete();
        return area.FindZoneOf(card) is { } zone ? For(zone, area) : null;
    }

    private CardTag For(ICardSpace zone, OnePiecePlayArea area) => zone switch
    {
        AttachedCards => Given,
        _ when zone.IsSame(area.Hand) => Hand,
        _ when zone.IsSame(area.Deck) => Deck,
        _ when zone.IsSame(area.Trash) => Trash,
        _ when zone.IsSame(area.Life) => Life,
        _ when zone.IsSame(area.Leader) => Leader,
        _ when zone.IsSame(area.CharacterArea) => Character,
        _ when zone.IsSame(area.Stage) => Stage,
        _ when zone.IsSame(area.DonArea) => DonArea,
        _ when zone.IsSame(area.DonDeck) => DonDeck,
        _ when zone.IsSame(area.Resolution) => Resolution,
        _ => throw new System.NotSupportedException($"{nameof(OnePieceCardTags)} {ResourcePath} has no tag for a {zone.GetType().Name}"),
    };
}
