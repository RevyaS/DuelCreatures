using System.Collections.Generic;
using ArC.CardGames.Hololive;
using ArC.CardGames.Vanguard;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.YuGiOh;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// Every game's gacha, each with a system that suits the game. Pulled cards are kept in the profile; only Vanguard's decks
/// need them (<see cref="DeckGame.CountsOwned"/>). To try one without a profile: DebugBoardRunner/GachaDebug.tscn.
/// </summary>
public static class GachaGames
{
    const string SetsDirectory = "res://Data/GachaSets";

    static readonly Color[] rainbow = [new("#4fa3ff"), new("#6f6bff"), new("#a35cff"), new("#d46bff"), new("#4fd1ff")];

    /// <summary>A booster box like the real one: it holds a fixed number of each hit, so finishing it is never unlucky.</summary>
    public static GachaGame Vanguard { get; } = CreateVanguard();

    /// <summary>Odds with a safety net: every hit is rolled, and every bundle of packs has at least its guaranteed ones.</summary>
    public static GachaGame YuGiOh { get; } = CreateYuGiOh();

    /// <summary>A banner: the set's featured members come more often than others of their rarity.</summary>
    public static GachaGame Hololive { get; } = CreateHololive();

    /// <summary>A lottery box (Ichiban Kuji): whoever opens its last pack also gets the box's prize.</summary>
    public static GachaGame WeissSchwarz { get; } = CreateWeissSchwarz();

    public static IReadOnlyList<GachaGame> All { get; } = [ Vanguard, YuGiOh, Hololive, WeissSchwarz ];

    private static GachaGame CreateVanguard()
    {
        Rarity common = new("C", "Common", 0, [new("#a8743f")], DustTickets: 5);
        Rarity rare = new("R", "Rare", 1, [new("#c9d1d9")], DustTickets: 15);
        Rarity doubleRare = new("RR", "Double Rare", 2, [new("#f2c14e")], DustTickets: 50);
        Rarity tripleRare = new("RRR", "Triple Rare", 3, rainbow, DustTickets: 150);
        return new("Vanguard", SetsDirectory)
        {
            Rarities = [ common, rare, doubleRare, tripleRare ],
            FillerOdds = GachaOdds.Always(common),
            HitOdds = GachaOdds.Always(rare),
            DefaultBoxHits = new Dictionary<string, int> { [tripleRare.Id] = 1, [doubleRare.Id] = 2 },
            ImpactFrom = doubleRare,
            PackColor = new("#2b3f73"),
            Cards = decks => decks.Vanguard,
            Sleeve = sleeves => sleeves.For<VanguardCard>(),
            OwnedIn = profile => profile.OwnedCards,
            SfxStreams = PackSounds(tripleRare),
        };
    }

    private static GachaGame CreateYuGiOh()
    {
        Rarity normal = new("N", "Normal", 0, [new("#8d99a6")], DustTickets: 5);
        Rarity rare = new("R", "Rare", 1, [new("#5fa8e8")], DustTickets: 15);
        Rarity super = new("SR", "Super Rare", 2, [new("#f2c14e")], DustTickets: 50);
        Rarity ultra = new("UR", "Ultra Rare", 3, rainbow, DustTickets: 150);
        return new("YuGiOh", $"{SetsDirectory}/YuGiOh")
        {
            Rarities = [ normal, rare, super, ultra ],
            FillerOdds = new((normal, 78), (rare, 20), (super, 2)),
            HitOdds = new((rare, 75), (super, 20), (ultra, 5)),
            DefaultBoxHits = new Dictionary<string, int> { [ultra.Id] = 1, [super.Id] = 2 },
            MaxCopies = 3,
            ImpactFrom = super,
            PackColor = new("#5a2a6b"),
            Cards = decks => decks.YuGiOh,
            Sleeve = sleeves => sleeves.For<YuGiOhCard>(),
            OwnedIn = profile => profile.CardsOf(CardStyles.For<YuGiOhCard>().Id),
            SfxStreams = PackSounds(ultra),
        };
    }

    private static GachaGame CreateHololive()
    {
        Rarity common = new("C", "Common", 0, [new("#9fb4c7")], DustTickets: 5);
        Rarity uncommon = new("U", "Uncommon", 1, [new("#6fd6c0")], DustTickets: 10);
        Rarity rare = new("R", "Rare", 2, [new("#5cb8ff")], DustTickets: 15);
        Rarity doubleRare = new("RR", "Double Rare", 3, [new("#ff8fc7")], DustTickets: 50);
        Rarity oshi = new("OSR", "Oshi Super Rare", 4, rainbow, DustTickets: 150);
        return new("Hololive", $"{SetsDirectory}/Hololive")
        {
            Rarities = [ common, uncommon, rare, doubleRare, oshi ],
            FillerOdds = new((common, 70), (uncommon, 30)),
            HitOdds = new((rare, 77), (doubleRare, 20), (oshi, 3)),
            DefaultBoxHits = new Dictionary<string, int> { [oshi.Id] = 1, [doubleRare.Id] = 3 },
            ImpactFrom = doubleRare,
            PackColor = new("#2f9fc4"),
            Cards = decks => decks.Hololive,
            Sleeve = sleeves => sleeves.For<HololiveCard>(),
            OwnedIn = profile => profile.CardsOf(CardStyles.For<HololiveCard>().Id),
            SfxStreams = PackSounds(oshi),
        };
    }

    private static GachaGame CreateWeissSchwarz()
    {
        Rarity common = new("C", "Common", 0, [new("#9a9a9a")], DustTickets: 5);
        Rarity uncommon = new("U", "Uncommon", 1, [new("#7fc97f")], DustTickets: 10);
        Rarity rare = new("R", "Rare", 2, [new("#c9d1d9")], DustTickets: 15);
        Rarity doubleRare = new("RR", "Double Rare", 3, [new("#f2c14e")], DustTickets: 50);
        Rarity special = new("SP", "Special", 4, rainbow, DustTickets: 200);
        return new("Weiss Schwarz", $"{SetsDirectory}/WeissSchwarz")
        {
            Rarities = [ common, uncommon, rare, doubleRare, special ],
            FillerOdds = new((common, 65), (uncommon, 35)),
            HitOdds = GachaOdds.Always(rare),
            DefaultBoxHits = new Dictionary<string, int> { [doubleRare.Id] = 4 },
            ImpactFrom = doubleRare,
            PackColor = new("#8c2f39"),
            Cards = decks => decks.WeissSchwarz,
            Sleeve = sleeves => sleeves.For<WeissSchwarzCard>(),
            OwnedIn = profile => profile.CardsOf(CardStyles.For<WeissSchwarzCard>().Id),
            SfxStreams = PackSounds(special),
        };
    }

    // The sounds of a pack being opened, stronger ones for the game's highest rarity
    private static Dictionary<(GachaCue Cue, string? RarityId), string> PackSounds(Rarity highest)
    {
        const string Path = "res://Assets/YuGiOh/Sfx/";
        return new()
        {
            [(GachaCue.AnticipationStep, null)] = Path + "SE_PACK_UPGRAD_01.wav",
            [(GachaCue.AnticipationStep, highest.Id)] = Path + "SE_PACK_UPGRAD_01_UR.wav",
            [(GachaCue.PackBurst, null)] = Path + "SE_PACKOPEN_03_CUT.wav",
            [(GachaCue.CardDealt, null)] = Path + "SE_PACK_CARD_MOVE_01.wav",
            [(GachaCue.LateHit, null)] = Path + "SE_PACK_UPGRAD_02.wav",
            [(GachaCue.Flip, null)] = Path + "SE_PACK_CARD_MOVE_02.wav",
            [(GachaCue.HitCharge, null)] = Path + "SE_PACK_CARD_SHAKE.wav",
            [(GachaCue.HitImpact, null)] = Path + "SE_PACKOPEN_CARD_SR.wav",
            [(GachaCue.HitImpact, highest.Id)] = Path + "SE_PACKOPEN_CARD_UR.wav",
        };
    }
}
