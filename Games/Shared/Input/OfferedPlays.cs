using System.Collections.Generic;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;

/// <summary>Finds the plays of a card among what ArC offers.</summary>
public static class OfferedPlays
{
    /// <summary>The offered plays of <paramref name="card"/> (an event, a support) for this effect, pressed in its details.</summary>
    public static IEnumerable<PlayAbilityRequest> PlaysOf(this ActionChoice offered, CardBase card, ISkill skill)
        => offered.WhereOf<PlayAbilityRequest>(play => play.Card.IsSame(card) && (play.Effect is null || play.Effect.IsSame(skill)));
}
