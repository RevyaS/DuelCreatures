using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>
/// Hololive's own answers to Choose and Confirm: "Redraw your hand?" shows the hand on the card prompt screen (HololiveInput.CardPrompt) with
/// <paramref name="redrawText"/> | <paramref name="keepText"/>; the mulligan's center and back stage are placed on the
/// field selection screen (HololiveMulliganStrategy), the cheer step's member is picked on it (HololiveCheerStrategy),
/// and so is the member getting a life cheer after a down (HololiveLifeCheerStrategy); a new center is dragged from the
/// back stage on the board (HololiveNewCenterStrategy);
/// any other card pick goes to HololiveCardSelection (stage members on the field selection screen, the rest on the card
/// selection screen); every other question goes to the shared prompts.
/// </summary>
public sealed class HololiveChoices(HololiveInput input, string redrawText, string keepText) : GameChoices
{
    readonly HololiveMulliganStrategy mulligan = new(input);
    readonly HololiveCheerStrategy cheer = new(input);
    readonly HololiveCardSelection cardSelection = new(input);
    readonly HololiveLifeCheerStrategy lifeCheer = new(input);
    readonly HololiveNewCenterStrategy newCenter = new(input);

    public override async Task<IReadOnlyList<T>?> TryChoose<T>(Choosing<T> question)
        => question is Choosing<CardInPlay> members && HololiveLifeCheerStrategy.Answers(question)
            ? (IReadOnlyList<T>)await lifeCheer.Answer(members)
            : null;

    public override async Task<bool?> TryConfirm(Confirmation question) => question.Purpose switch
    {
        HololiveMulliganQuestion.Redraw => await input.CardPrompt.Confirm(
            input.PlayArea.Hand.Cards.ToList(), question.Prompt, redrawText, keepText, input.GoesFirst),
        _ => null,
    };

    public override async Task<IReadOnlyList<CardBase>?> ChooseCards(Choosing<CardBase> question)
    {
        if(HololiveMulliganStrategy.Answers(question.Purpose)) return await mulligan.Answer(question);
        if(HololiveCheerStrategy.Answers(question.Purpose)) return await cheer.Answer(question);
        if(HololiveNewCenterStrategy.Answers(question.Purpose)) return await newCenter.Answer(question);
        return await cardSelection.Choose(question);
    }
}
