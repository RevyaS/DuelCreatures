using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.WeissSchwarz;
using Godot;

/// <summary>
/// Weiss Schwarz's card tags (WeissSchwarzCardTags.tres): one per place a card offered to pick can be in.
/// <see cref="For"/> finds the place holding a card in a play area and gives its tag.
/// </summary>
[GlobalClass]
public partial class WeissSchwarzCardTags : CardIndicators
{
    [Export] public CardTag Hand { get; set; } = null!;
    [Export] public CardTag Deck { get; set; } = null!;
    [Export] public CardTag WaitingRoom { get; set; } = null!;
    [Export] public CardTag Memory { get; set; } = null!;
    [Export] public CardTag Level { get; set; } = null!;
    [Export] public CardTag Stock { get; set; } = null!;
    [Export] public CardTag Clock { get; set; } = null!;
    [Export] public CardTag Climax { get; set; } = null!;
    /// <summary>A center or back stage position.</summary>
    [Export] public CardTag Stage { get; set; } = null!;
    /// <summary>Being checked or resolved (the check zone, the damage resolution zone).</summary>
    [Export] public CardTag Resolution { get; set; } = null!;

    /// <summary>The tag of the place in <paramref name="area"/> holding <paramref name="card"/>, or null when none of its places does.</summary>
    public CardTag? For(CardBase card, WeissSchwarzPlayArea area)
    {
        EnsureComplete();
        // A character on the stage is held as a card in play
        if(area.StagePositions.Any(stage => ReferenceEquals(stage.InPlay?.Card, card))) return Stage;
        var zone = area.Zones.FirstOrDefault(zone => zone is ICardSource source && source.Holds(card));
        return zone is null ? null : For(zone, area);
    }

    private CardTag For(ICardSpace zone, WeissSchwarzPlayArea area) => zone switch
    {
        StagePosition => Stage,
        _ when ReferenceEquals(zone, area.Hand) => Hand,
        _ when ReferenceEquals(zone, area.Deck) => Deck,
        _ when ReferenceEquals(zone, area.WaitingRoom) => WaitingRoom,
        _ when ReferenceEquals(zone, area.Memory) => Memory,
        _ when ReferenceEquals(zone, area.Level) => Level,
        _ when ReferenceEquals(zone, area.Stock) => Stock,
        _ when ReferenceEquals(zone, area.Clock) => Clock,
        _ when ReferenceEquals(zone, area.Climax) => Climax,
        _ when ReferenceEquals(zone, area.DamageResolution) || ReferenceEquals(zone, area.CheckZone) => Resolution,
        _ => throw new System.NotSupportedException($"{nameof(WeissSchwarzCardTags)} {ResourcePath} has no tag for a {zone.GetType().Name}"),
    };
}
