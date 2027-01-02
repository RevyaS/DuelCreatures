using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;

/// <summary>
/// The summons (and monster Sets) among what ArC offers in a Main Phase: which there are for a monster, and the request
/// of each. What touch asks for them is YuGiOhMainPhaseStrategy's.
/// </summary>
public sealed class YuGiOhSummons(ActionChoice offered, YuGiOhPlayArea area)
{
    #region Normal
    /// <summary>Whether <paramref name="card"/> can be Normal Summoned (or Set).</summary>
    public bool CanNormal(CardBase card, bool setting) => Normal(card, setting) is not null;

    /// <summary>
    /// Whether it can be, onto <paramref name="zone"/>: an empty zone takes any offered summon or Set; an occupied one of
    /// the player's only a tribute summon or Set (its monster can be one of the tributes).
    /// </summary>
    public bool CanNormalTo(CardBase card, MonsterZone zone, bool setting) => CanNormal(card, setting)
        && (zone.Card is null || card is YuGiOhNormalMonsterCard monster && YuGiOhGameRules.TributesNeeded(monster) > 0 && area.ControlledMonsterZones.ContainsSame(zone));

    /// <summary>The offered summon (or Set) of <paramref name="monster"/>, onto <paramref name="zone"/>; ArC asks for its tributes.</summary>
    public Request NormalTo(CardBase monster, MonsterZone zone, bool setting)
    {
        var play = Normal(monster, setting)
            ?? throw new InvalidOperationException($"No offered {(setting ? "Set" : "Normal Summon")} of {monster.Name}. Offered: {offered}");
        return play with { To = zone };
    }

    // ArC offers one per monster, its zone left open
    private PlayUnitRequest? Normal(CardBase card, bool setting)
        => offered.OfType<PlayUnitRequest>().FirstOrDefault(play => play.Card.IsSame(card)
            && (setting ? play.Mechanic is NormalSet : play.Mechanic is NormalSummon));
    #endregion

    #region From the Extra Deck
    /// <summary>Whether any monster can be summoned from the Extra Deck.</summary>
    public bool AnyFromExtraDeck => offered.Contains<PlayUnitRequest>(play => play.Mechanic is XyzSummonMechanic or SynchroSummonMechanic or LinkSummon or ContactFusionMechanic);

    public bool CanXyz(CardBase monster) => XyzPlays(monster).Any();

    /// <summary>The offered Xyz Summon of <paramref name="monster"/> (its own materials before an alternative's); ArC asks for its materials, then its zone.</summary>
    public Request Xyz(CardBase monster)
        => XyzPlays(monster).OrderBy(play => ((XyzSummonMechanic)play.Mechanic).Alternative is null ? 0 : 1).First();

    private IEnumerable<PlayUnitRequest> XyzPlays(CardBase monster)
        => offered.WhereOf<PlayUnitRequest>(play => play.Card.IsSame(monster) && play.Mechanic is XyzSummonMechanic);

    public bool CanSynchro(CardBase monster) => SynchroPlays(monster).Any();

    /// <summary>The offered Synchro Summon of <paramref name="monster"/>; ArC asks for its materials, then its zone and position.</summary>
    public Request Synchro(CardBase monster) => SynchroPlays(monster).First();

    private IEnumerable<PlayUnitRequest> SynchroPlays(CardBase monster)
        => offered.WhereOf<PlayUnitRequest>(play => play.Card.IsSame(monster) && play.Mechanic is SynchroSummonMechanic);

    public bool CanLink(CardBase monster) => LinkPlays(monster).Any();

    /// <summary>The offered Link Summon of <paramref name="monster"/>; ArC asks for its materials, then its zone.</summary>
    public Request Link(CardBase monster) => LinkPlays(monster).First();

    private IEnumerable<PlayUnitRequest> LinkPlays(CardBase monster)
        => offered.WhereOf<PlayUnitRequest>(play => play.Card.IsSame(monster) && play.Mechanic is LinkSummon);
    #endregion

    #region Alternative
    // A monster's own way to be Special Summoned (its AlternativeSummons): a Contact Fusion from the Extra Deck, or a
    // tribute procedure from the hand or, when it says so, the Graveyard. ArC offers one play per way and place, then asks
    // for the monsters it uses and its zone.

    /// <summary>Whether <paramref name="monster"/> has an own way offered.</summary>
    public bool HasAlternative(CardBase monster)
        => offered.Contains<PlayUnitRequest>(play => play.Card.IsSame(monster) && AlternativeOf(play) is not null);

    /// <summary>Whether <paramref name="summon"/> of <paramref name="monster"/> is offered from where it is.</summary>
    public bool CanAlternative(CardBase monster, ICardSpace? from, AlternativeSummon summon)
        => offered.Contains<PlayUnitRequest>(play => IsAlternative(play, monster, summon) && PlaceOf(play).IsSame(from));

    /// <summary>Whether a monster in the Graveyard has an own way offered from there.</summary>
    public bool AnyAlternativeFromGraveyard
        => offered.Contains<PlayUnitRequest>(play => AlternativeOf(play) is not null && PlaceOf(play).IsSame(area.Graveyard));

    public Request Alternative(CardBase monster, AlternativeSummon summon)
        => offered.GetSingle<PlayUnitRequest>(play => IsAlternative(play, monster, summon));

    private static bool IsAlternative(PlayUnitRequest play, CardBase monster, AlternativeSummon summon)
        => play.Card.IsSame(monster) && AlternativeOf(play).IsSame(summon);

    // Where the monster of an alternative summon is
    private ICardSpace PlaceOf(PlayUnitRequest play) => play.Mechanic switch
    {
        ContactFusionMechanic => area.ExtraMonsterDeck,
        TributeProcedureMechanic { FromGraveyard: true } => area.Graveyard,
        _ => area.Hand,
    };

    private static AlternativeSummon? AlternativeOf(PlayUnitRequest play) => play.Mechanic switch
    {
        ContactFusionMechanic fusion => fusion.Procedure,
        TributeProcedureMechanic tribute => tribute.Procedure,
        _ => null,
    };
    #endregion
}
