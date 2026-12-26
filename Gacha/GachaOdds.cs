using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>The rarities one card of a pack can have, each with its weight: 90 and 10 are 90% and 10%.</summary>
public sealed record GachaOdds(params (Rarity Rarity, double Weight)[] Weights)
{
    public IEnumerable<Rarity> Rarities => Weights.Where(each => each.Weight > 0).Select(each => each.Rarity);

    public static GachaOdds Always(Rarity rarity) => new((rarity, 1));

    public Rarity Roll(Random random)
    {
        double rolled = random.NextDouble() * Weights.Sum(each => each.Weight);
        foreach(var (rarity, weight) in Weights)
        {
            if(rolled < weight) return rarity;
            rolled -= weight;
        }
        return Rarities.Last();
    }
}
