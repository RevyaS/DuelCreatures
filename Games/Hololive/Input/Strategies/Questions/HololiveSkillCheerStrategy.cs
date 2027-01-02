using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>
/// The member a skill sends cheers to, on the field selection screen: tap a member to select it and read its details, then
/// Confirm (as in HololiveCheerStrategy). Answers HololivePick.CheerTo's questions of exactly one member.
/// </summary>
public sealed class HololiveSkillCheerStrategy(HololiveInput input) : QuestionStrategy<CardBase>
{
    public override bool Handles(Choosing<CardBase> question)
        => question is { Purpose: HololivePick.CheerTo, Minimum: 1, Maximum: 1 } && question.Offered.All(input.OnStage);

    public override Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question)
        => input.Views.FieldSelect.ConfirmCardOnField(question, input.ShowDetails);
}
