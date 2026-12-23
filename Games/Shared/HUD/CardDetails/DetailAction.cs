using System.Collections.Generic;
using ArC.CardGames.Rules;
using ArC.CardGames.Skills;

/// <summary>
/// Something a card can do that isn't one of its skills in ArC but reads like one in its details (e.g. a YuGiOh
/// monster's own way to be Special Summoned): its <see cref="Text"/> is a row of the skill list, picked like a skill and
/// used with the details' %Activate button, which then reads <see cref="ButtonLabel"/>. <see cref="Skill"/> is what the
/// activation gate is asked about and given.
/// </summary>
public sealed record DetailAction(ISkill Skill, CardText Text, string ButtonLabel);

/// <summary>The detail actions a card has besides its skills, from the details root (CardDetailsView, per game).</summary>
public interface IDetailActions
{
    IEnumerable<DetailAction> ActionsOf(CardDetail detail);
}
