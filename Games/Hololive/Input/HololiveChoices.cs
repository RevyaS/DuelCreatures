using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// Hololive's own answers to Choose and Confirm: the mulligan's center and back stage are placed on the field selection
/// screen (HololiveMulliganStrategy); every other question goes to the shared prompts.
/// </summary>
public sealed class HololiveChoices(HololiveInput input) : GameChoices
{
    readonly HololiveMulliganStrategy mulligan = new(input);

    public override async Task<IReadOnlyList<CardBase>?> ChooseCards(Choosing<CardBase> question)
        => HololiveMulliganStrategy.Answers(question.Purpose) ? await mulligan.Answer(question) : await base.ChooseCards(question);
}
