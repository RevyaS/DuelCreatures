using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;

/// <summary>
/// Several skills wait at once: the one swiped up on the swipe-up picker resolves first. A tap shows the skill
/// (<paramref name="showDetails"/>). The only one waiting is picked without asking. Each card is tagged with where it is
/// (<paramref name="tagOf"/>: the game's tags). One of a card's alternatives (e.g. which Encore) shows the same card for each, so
/// those are tagged with their skill's label instead. When none may be picked, the question's own prompt is shown, and Cancel picks none.
/// </summary>
public sealed class SkillOrderQuestionStrategy(SwipeUpPicker picker, string hint, Func<CardBase, CardTag?> tagOf, Action<CardDetail> showDetails) : QuestionStrategy<ActivateSkillRequest>
{
    public override async Task<IReadOnlyList<ActivateSkillRequest>> Answer(Choosing<ActivateSkillRequest> question)
    {
        if(question.Offered.Count == 1 && question.Minimum == 1) return question.Offered;
        var canDecline = question.Minimum == 0;
        var (picked, skill) = await picker.PickOne(canDecline ? question.Prompt : hint,
            question.Offered.Select(activation => new SwipeUpOption<ActivateSkillRequest>(activation.Card, activation, Tag(activation))).ToList(),
            canCancel: canDecline, activation => showDetails(CardDetail.FocusedOn(activation)));
        return picked ? [ skill ] : [];

        CardTag? Tag(ActivateSkillRequest activation)
            => question.Purpose is Alternatives ? new CardTag { Text = activation.Skill.Label } : tagOf(activation.Card);
    }
}
