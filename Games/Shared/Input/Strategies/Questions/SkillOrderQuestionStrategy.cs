using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;

/// <summary>
/// Several skills wait at once: the one swiped up on the swipe-up picker resolves first. A tap shows the skill
/// (<paramref name="showDetails"/>). The only one waiting is picked without asking.
/// </summary>
public sealed class SkillOrderQuestionStrategy(SwipeUpPicker picker, string hint, Action<CardDetail> showDetails) : QuestionStrategy<ActivateSkillRequest>
{
    public override async Task<IReadOnlyList<ActivateSkillRequest>> Answer(Choosing<ActivateSkillRequest> question)
    {
        if(question.Offered.Count == 1 && question.Minimum == 1) return question.Offered;
        var (_, skill) = await picker.PickOne(hint,
            question.Offered.Select(activation => new SwipeUpOption<ActivateSkillRequest>(activation.Card, activation)).ToList(),
            canCancel: false, activation => showDetails(CardDetail.FocusedOn(activation)));
        return [ skill ];
    }
}
