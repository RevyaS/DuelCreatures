using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;

/// <summary>
/// The player's skills being activated or resolved, innermost last (a skill used while another one resolves is on
/// top), and whichever card asks them something now, the opponent's too. The input provider feeds it from ArC's skill
/// events and questions; every view of "the skill asking" reads it (the pinned
/// ResolvingSkillDetails, an input view's skill banner), so they always agree.
/// </summary>
public sealed class ResolvingSkills
{
    readonly List<(CardBase Card, ISkill Skill)> resolving = [];

    // Whose question is being answered, when it says so
    (CardBase Card, ISkill? Skill)? asking;

    /// <summary>What asks now, else the innermost skill being used, or null. Without a skill, the card itself asks.</summary>
    public (CardBase Card, ISkill? Skill)? Current => asking ?? (resolving.Count == 0 ? null : resolving[^1]);

    /// <summary>
    /// Whether the player is being asked something now (the input provider sets it once the board is idle and clears it
    /// on the answer). The skill is pinned only then: while the board plays what the answer started (a counter blast's
    /// flips), the board is to be seen.
    /// </summary>
    public bool IsAsking { get; private set; }

    public event Action? Changed;

    /// <summary>
    /// Runs <paramref name="answer"/> (a question being answered) with <see cref="IsAsking"/> set, <paramref name="by"/>
    /// being <see cref="Current"/> meanwhile; null when the question doesn't say whose it is.
    /// </summary>
    public async Task<T> Asking<T>(QuestionSource? by, Func<Task<T>> answer)
    {
        SetAsking(true, by is null ? null : AskerIn(by));
        try { return await answer(); }
        finally { SetAsking(false, null); }
    }

    private static (CardBase, ISkill?) AskerIn(QuestionSource by) => by switch
    {
        SkillQuestionSource source => (source.Card, source.Skill),
        CardPlayQuestionSource source => (source.Card, null),
        _ => throw new NotSupportedException($"{by.GetType().Name} is a new kind of question source: say who asks in {nameof(ResolvingSkills)}"),
    };

    private void SetAsking(bool isAsking, (CardBase, ISkill?)? by)
    {
        IsAsking = isAsking;
        asking = by;
        Changed?.Invoke();
    }

    /// <summary><paramref name="skill"/> of <paramref name="card"/> started asking the player things.</summary>
    public void Started(CardBase card, ISkill skill)
    {
        resolving.Add((card, skill));
        Changed?.Invoke();
    }

    /// <summary><paramref name="skill"/> is done: the skill around it (if any) is current again.</summary>
    public void Finished(ISkill skill)
    {
        var index = resolving.FindLastIndex(entry => entry.Skill.IsSame(skill));
        if(index < 0) return;
        resolving.RemoveAt(index);
        Changed?.Invoke();
    }
}
