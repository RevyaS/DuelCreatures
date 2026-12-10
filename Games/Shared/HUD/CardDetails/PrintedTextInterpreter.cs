using ArC.CardGames.Rules;
using ArC.CardGames.Skills;

/// <summary>
/// Skills as printed on the card (ArC's <see cref="Skill.Text"/>, keywords included); empty for a skill with no text
/// written, which the skill parts leave out (a button to activate one reads its name instead).
/// </summary>
public sealed class PrintedTextInterpreter : ISkillTextInterpreter
{
    public static PrintedTextInterpreter Instance { get; } = new();

    public string Describe(ISkill skill) => skill is Skill { Text: { } text } ? text.ToString() : string.Empty;

    public CardText TextOf(ISkill skill) => skill is Skill { Text: { } text } ? text : new(string.Empty);
}
