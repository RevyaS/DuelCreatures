using ArC.CardGames.Rules;
using ArC.CardGames.YuGiOh;

/// <summary>
/// A monster's own way to be Special Summoned (ArC's AlternativeSummon: a Contact Fusion, a tribute procedure), as a
/// row of its details: picked like a skill, used with the Alternative Summon button. Not a skill in ArC; the main
/// phase strategy answers its activation with the offered summon.
/// </summary>
public sealed record AlternativeSummonSkill(AlternativeSummon Summon) : ISkill;
