using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// Hololive's own answers to Choose and Confirm: the mulligan's center and back stage are placed on the field selection
/// screen (HololiveMulliganStrategy), the cheer step's member is picked on it (HololiveCheerStrategy); every other question goes to the shared prompts.
/// </summary>
public sealed class HololiveChoices(HololiveInput input) : GameChoices
{
    readonly HololiveMulliganStrategy mulligan = new(input);
    readonly HololiveCheerStrategy cheer = new(input);

    public override async Task<IReadOnlyList<CardBase>?> ChooseCards(Choosing<CardBase> question)
    {
        if(HololiveMulliganStrategy.Answers(question.Purpose)) return await mulligan.Answer(question);
        if(HololiveCheerStrategy.Answers(question.Purpose)) return await cheer.Answer(question);
        return await base.ChooseCards(question);
    }
}
