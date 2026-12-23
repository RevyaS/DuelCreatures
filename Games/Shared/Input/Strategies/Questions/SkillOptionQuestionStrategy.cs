using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;

/// <summary>
/// "Choose one of", on the swipe-up picker: one card per option, all the card whose skill asks
/// (<paramref name="cardAsking"/>), the option as its tag; the one swiped up applies. A tap shows the option alone
/// (<paramref name="showDetails"/>). The only option of a question that must be answered is picked without asking.
/// </summary>
public sealed class SkillOptionQuestionStrategy(SwipeUpPicker picker, Func<IQuestionPurpose, CardBase?> cardAsking, Action<CardDetail> showDetails) : QuestionStrategy<SkillOption>
{
    public override async Task<IReadOnlyList<SkillOption>> Answer(Choosing<SkillOption> question)
    {
        if(question.Offered.Count == 1 && question.Minimum == 1) return question.Offered;
        var card = cardAsking(question.Purpose)
            ?? throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(SkillOption), "no skill is being used, so there's no card to show its options on");
        var (picked, option) = await picker.PickOne(question.Prompt,
            question.Offered.Select(option => new SwipeUpOption<SkillOption>(card, option, new CardTag { Text = option.Label })).ToList(),
            question.CanCancel, shown => showDetails(new CardDetail(card) { FocusText = shown.Label }));
        return picked ? [ option ] : [];
    }
}
