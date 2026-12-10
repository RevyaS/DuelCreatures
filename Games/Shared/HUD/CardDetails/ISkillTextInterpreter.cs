using ArC.CardGames.Rules;
using ArC.CardGames.Skills;

/// <summary>A game's way of writing a skill as text, for the card details' skill parts.</summary>
public interface ISkillTextInterpreter
{
    string Describe(ISkill skill);

    /// <summary>The skill's text with its keywords (CardText), for parts that link them; by default <see cref="Describe"/>, with none.</summary>
    CardText TextOf(ISkill skill) => new(Describe(skill));
}
