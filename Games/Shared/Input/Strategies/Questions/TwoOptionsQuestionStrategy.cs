using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;

/// <summary>
/// "Choose one of" two that must be answered (e.g. the top or the bottom of the deck): the card whose skill asks on the card
/// prompt screen, a button for each. A game that wants it lists it before the shared SkillOptionQuestionStrategy.
/// </summary>
public sealed class TwoOptionsQuestionStrategy(CardPromptView screen) : QuestionStrategy<SkillOption>
{
    public override bool Handles(Choosing<SkillOption> question)
        => question is { Offered.Count: 2, Minimum: 1, Maximum: 1, CanCancel: false, AskedBy.Card: not null };

    public override async Task<IReadOnlyList<SkillOption>> Answer(Choosing<SkillOption> question)
    {
        var (first, second) = (question.Offered[0], question.Offered[1]);
        return [ await screen.Confirm([ question.AskedBy!.Card ], question.Prompt, first.Label, second.Label) ? first : second ];
    }
}
