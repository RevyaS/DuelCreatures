using System.Linq;
using ArC.CardGames.Vanguard;

/// <summary>
/// How many of a player's triggers and sentinels both players have seen: those on their circles and in their soul, damage
/// and drop zone. Nothing of a hand or deck is counted, so it gives nothing away.
/// </summary>
public readonly record struct SeenCards(int Critical, int Draw, int Stand, int Heal, int Sentinel)
{
    public static SeenCards Of(VanguardPlayArea area)
    {
        var seen = area.Units.Where(circle => !circle.IsEmpty).Select(circle => circle.Card!)
            .Concat(area.Soul.Cards).Concat(area.DamageZone.Cards).Concat(area.DropZone.Cards)
            .OfType<VanguardCard>().ToList();
        int Triggers(VanguardTrigger trigger) => seen.Count(card => card.Trigger == trigger);
        return new(Triggers(VanguardTrigger.CRITICAL), Triggers(VanguardTrigger.DRAW), Triggers(VanguardTrigger.STAND),
            Triggers(VanguardTrigger.HEAL), seen.Count(card => card.Has(VanguardKeyword.SENTINEL)));
    }
}
