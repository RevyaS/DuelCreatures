using System;
using System.Collections.Generic;
using System.Linq;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// One card game's gacha: its rarities, what a box and a pack hold, and its sounds. A pack's last card is its hit; the others
/// are fillers. What differs per set (cards, prices, featured cards, the box's prize) is in the set's yaml.
/// </summary>
public sealed record GachaGame(string Name, string SetsDirectory)
{
    /// <summary>Lowest tier first. Ids are what the set yaml files use.</summary>
    public required IReadOnlyList<Rarity> Rarities { get; init; }

    /// <summary>The rarity of every card but the hit.</summary>
    public required GachaOdds FillerOdds { get; init; }

    /// <summary>The rarity of the hits no guarantee took.</summary>
    public required GachaOdds HitOdds { get; init; }

    /// <summary>Guaranteed hits per box (rarity id -> packs), a set's yaml can override them with "Hits".</summary>
    public required IReadOnlyDictionary<string, int> DefaultBoxHits { get; init; }

    /// <summary>Chance per pack that one filler of the lowest rarity is upgraded a tier, rolled with the box and revealed late in the arc.</summary>
    public float LateHitChance { get; init; } = 0.15f;

    /// <summary>Copies kept per card, every copy past it turns into its rarity's DustTickets.</summary>
    public int MaxCopies { get; init; } = 4;

    /// <summary>From this rarity up a card opens with an impact.</summary>
    public required Rarity ImpactFrom { get; init; }

    /// <summary>A pack while its set has no art.</summary>
    public required Color PackColor { get; init; }

    /// <summary>The game's cards.</summary>
    public required Func<PlayerDecks, DeckGame> Cards { get; init; }
    public required Func<PlayerSleeves, SleeveInfo> Sleeve { get; init; }

    /// <summary>The cards of the game a profile owns (card id to copies): where pulled cards go.</summary>
    public required Func<Profile, Dictionary<string, int>> OwnedIn { get; init; }

    /// <summary>(cue, rarity id) -> stream; a null rarity id is the fallback for every rarity. Cues without a stream are silent.</summary>
    public IReadOnlyDictionary<(GachaCue Cue, string? RarityId), string> SfxStreams { get; init; } = new Dictionary<(GachaCue Cue, string? RarityId), string>();

    public Rarity Lowest => Rarities[0];
    public Rarity Highest => Rarities[^1];

    public Rarity? FindRarity(string id) => Rarities.FirstOrDefault(rarity => rarity.Id == id);

    public Rarity GetRarity(string id) => FindRarity(id) ?? throw new KeyNotFoundException($"{Name}'s gacha has no rarity {id} ({nameof(GachaGames)})");

    /// <summary>The next tier up, null for the highest.</summary>
    public Rarity? Upgrade(Rarity rarity) => Rarities.FirstOrDefault(other => other.Tier == rarity.Tier + 1);

    /// <summary>How strong a card's impact is: 0 for none, up to 1 for the highest rarity.</summary>
    public float ImpactOf(Rarity rarity) => rarity.Tier < ImpactFrom.Tier ? 0 : (rarity.Tier - ImpactFrom.Tier + 1f) / (Highest.Tier - ImpactFrom.Tier + 1);
}
