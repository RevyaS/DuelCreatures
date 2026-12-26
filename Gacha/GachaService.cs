using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>A card out of an opened pack, with what owning it changed.</summary>
public sealed record PackCard(string CardId, Rarity Rarity, Rarity? LateHitFrom, bool IsNew, int DustedCopies, int DustTickets, bool IsBoxPrize = false)
{
    /// <summary>The rarity the card shows until its late hit.</summary>
    public Rarity ShownRarity => LateHitFrom ?? Rarity;
}

public sealed record HitProgress(Rarity Rarity, int Pulled, int Guaranteed)
{
    public bool Done => Pulled >= Guaranteed;
}

public sealed record PackResult(GachaSet Set, int PackIndex, IReadOnlyList<PackCard> Cards, int TicketsSpent)
{
    public int DustTickets => Cards.Sum(card => card.DustTickets);

    /// <summary>The best rarity the anticipation may hint, late hits stay a surprise.</summary>
    public Rarity HintedRarity => Cards.Select(card => card.ShownRarity).MaxBy(rarity => rarity.Tier)!;
}

/// <summary>Booster box simulation: rolls boxes, opens packs into a profile, dusts the copies past <see cref="GachaGame.MaxCopies"/>.</summary>
public static class GachaService
{
    /// <summary>The set's box in the profile, a new one when there is none or every pack was opened.</summary>
    public static GachaBox GetBox(Profile profile, GachaSet set, Random random)
    {
        if(profile.GachaBoxes.TryGetValue(set.Id, out var box) && box.PacksLeft > 0 && box.Packs.Count == set.PacksPerBox) return box;

        box = CreateBox(set, random);
        profile.GachaBoxes[set.Id] = box;
        return box;
    }

    /// <summary>Throws the set's box away, unopened packs included, for a freshly rolled one.</summary>
    public static GachaBox ResetBox(Profile profile, GachaSet set, Random random)
    {
        var box = CreateBox(set, random);
        profile.GachaBoxes[set.Id] = box;
        return box;
    }

    /// <summary>How many of each guaranteed hit were pulled from the box so far, best rarity first.</summary>
    public static List<HitProgress> GetHitProgress(GachaSet set, GachaBox box) => set.BoxHits
        .Where(hit => hit.Value > 0 && set.Game.FindRarity(hit.Key) is not null)
        .Select(hit => new HitProgress(
            set.Game.GetRarity(hit.Key),
            // The hit is a pack's last card, late hits only ever upgrade the others. Rolled hits can go over the guarantee
            Math.Min(hit.Value, box.Packs.Count(pack => pack.Opened && pack.Cards.Count > 0 && pack.Cards[^1].RarityId == hit.Key)),
            hit.Value))
        .OrderByDescending(progress => progress.Rarity.Tier)
        .ToList();

    public static GachaBox CreateBox(GachaSet set, Random random)
    {
        // One hit per pack: the guarantees, then rolled ones for the rest
        var hits = set.BoxHits
            .SelectMany(hit => Enumerable.Repeat(set.Game.GetRarity(hit.Key), Math.Max(0, hit.Value)))
            .Concat(Enumerable.Range(0, set.PacksPerBox).Select(_ => set.Game.HitOdds.Roll(random)))
            .Take(set.PacksPerBox)
            .ToArray();
        random.Shuffle(hits);

        return new GachaBox
        {
            SetId = set.Id,
            Packs = hits.Select(hit => CreatePack(set, hit, random)).ToList()
        };
    }

    /// <summary>A pack whose last card is a <paramref name="hit"/>. <paramref name="lateHit"/>: whether a filler is upgraded; null rolls it.</summary>
    public static GachaPack CreatePack(GachaSet set, Rarity hit, Random random, bool? lateHit = null)
    {
        var game = set.Game;
        var slots = Enumerable.Range(0, set.CardsPerPack - 1).Select(_ => game.FillerOdds.Roll(random)).Append(hit).ToList();
        var cards = PickCards(set, slots, random);

        var upgradable = Enumerable.Range(0, set.CardsPerPack - 1).Where(slot => slots[slot] == game.Lowest).ToList();
        if(upgradable.Count > 0 && game.Upgrade(game.Lowest) is Rarity upgraded && (lateHit ?? random.NextDouble() < game.LateHitChance))
        {
            int slot = upgradable[random.Next(upgradable.Count)];
            var taken = cards.Select(card => card.CardId).ToHashSet();
            cards[slot] = new PulledCard
            {
                CardId = PickCard(set, upgraded, taken, random),
                RarityId = upgraded.Id,
                LateHitFromRarityId = game.Lowest.Id
            };
        }
        return new GachaPack { Cards = cards };
    }

    private static List<PulledCard> PickCards(GachaSet set, IEnumerable<Rarity> slots, Random random)
    {
        HashSet<string> taken = [];
        return slots.Select(rarity =>
        {
            var cardId = PickCard(set, rarity, taken, random);
            taken.Add(cardId);
            return new PulledCard { CardId = cardId, RarityId = rarity.Id };
        }).ToList();
    }

    /// <summary>A random card of the rarity, one not already in the pack while there are any. Featured cards come first as often as the set says.</summary>
    private static string PickCard(GachaSet set, Rarity rarity, IReadOnlySet<string> taken, Random random)
    {
        var cards = set.GetCards(rarity);
        if(cards.Count == 0) throw new InvalidOperationException($"Set {set.Id} has no {rarity.Name} cards, run the gacha set validator");

        var fresh = cards.Where(card => !taken.Contains(card)).ToList();
        var pool = fresh.Count > 0 ? fresh : cards;
        var featured = pool.Where(card => set.Featured.Contains(card)).ToList();
        if(featured.Count > 0 && random.NextDouble() < set.FeaturedChance) pool = featured;
        return pool[random.Next(pool.Count)];
    }

    public static string? CanOpen(Profile profile, GachaSet set, GachaBox box, int packIndex)
    {
        if(packIndex < 0 || packIndex >= box.Packs.Count) return "No such pack";
        if(box.Packs[packIndex].Opened) return "This pack is already opened";
        if(profile.Resources.Tickets < set.TicketCost) return $"Not enough tickets, a pack costs {set.TicketCost}";
        return null;
    }

    /// <summary>Pays for the pack and adds its cards to the profile. The caller saves the profile.</summary>
    public static PackResult OpenPack(Profile profile, GachaSet set, int packIndex)
    {
        var box = profile.GachaBoxes.GetValueOrDefault(set.Id) ?? throw new InvalidOperationException($"No box of set {set.Id}");
        if(CanOpen(profile, set, box, packIndex) is string problem) throw new InvalidOperationException(problem);

        var pack = box.Packs[packIndex];
        pack.Opened = true;
        profile.Resources.Tickets -= set.TicketCost;

        var cards = pack.Cards.Select(card => Own(profile, set, card)).ToList();
        if(box.PacksLeft == 0 && set.BoxPrize is { } prize)
        {
            cards.Add(Own(profile, set, new PulledCard { CardId = prize, RarityId = set.Cards[prize] }) with { IsBoxPrize = true });
        }
        return new PackResult(set, packIndex, cards, set.TicketCost);
    }

    private static PackCard Own(Profile profile, GachaSet set, PulledCard pulled)
    {
        var rarity = set.Game.GetRarity(pulled.RarityId);
        var collection = set.Game.OwnedIn(profile);
        int owned = collection.GetValueOrDefault(pulled.CardId);
        int dusted = 0;

        if(owned < set.Game.MaxCopies) collection[pulled.CardId] = owned + 1;
        else dusted = 1;

        int dustTickets = dusted * rarity.DustTickets;
        profile.Resources.Tickets += dustTickets;

        var lateHitFrom = pulled.LateHitFromRarityId is null ? null : set.Game.GetRarity(pulled.LateHitFromRarityId);
        return new PackCard(pulled.CardId, rarity, lateHitFrom, IsNew: owned == 0, dusted, dustTickets);
    }
}
