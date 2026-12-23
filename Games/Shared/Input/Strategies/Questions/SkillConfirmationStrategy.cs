using System;
using System.Threading.Tasks;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;

/// <summary>"Use this skill?": its card on the swipe-up picker, swiped up to use it, Cancel not to. A tap shows the skill (<paramref name="showDetails"/>).</summary>
public sealed class SkillConfirmationStrategy(SwipeUpPicker picker, string hint, Action<CardDetail> showDetails) : IConfirmationStrategy
{
    public bool Handles(Confirmation question) => question.Purpose is ActivateSkillRequest;

    public async Task<bool> Answer(Confirmation question)
    {
        var activation = (ActivateSkillRequest)question.Purpose;
        var (picked, _) = await picker.PickOne(hint, [ new SwipeUpOption<ActivateSkillRequest>(activation.Card, activation) ],
            canCancel: true, shown => showDetails(CardDetail.FocusedOn(shown)));
        return picked;
    }
}
