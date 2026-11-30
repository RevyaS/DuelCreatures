using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>
/// The stage set up at the mulligan, on the field selection screen (the play area enlarged, the offered Debuts in a row):
/// the center, one Debut placed on it, then OK (HololiveMulliganQuestion.Center); the back stage, any number placed on
/// it, then OK (HololiveMulliganQuestion.BackStage). A tap on the space places the leftmost card, or a row card is dragged
/// onto it; a tap on a placed card takes it back. Nothing moves until OK.
/// </summary>
public sealed class HololiveMulliganStrategy(HololiveInput input)
{
    HololivePlayArea PlayArea => input.PlayArea;
    FieldSelectScreen FieldSelect => input.Screens.FieldSelect;

    /// <summary>Whether this strategy answers <paramref name="purpose"/>.</summary>
    public static bool Answers(IQuestionPurpose purpose) => purpose is HololiveMulliganQuestion.Center or HololiveMulliganQuestion.BackStage;

    public Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question) => question.Purpose switch
    {
        HololiveMulliganQuestion.Center => ChooseCenter(question),
        HololiveMulliganQuestion.BackStage => ChooseBackStage(question),
        _ => throw new ArgumentException($"{nameof(HololiveMulliganStrategy)} doesn't answer {question.Purpose}", nameof(question)),
    };

    // One Debut on the center space
    private async Task<IReadOnlyList<CardBase>> ChooseCenter(Choosing<CardBase> question)
    {
        var assigning = new Assigning<HololiveMemberCard, CenterPosition>(
            question.Offered.Cast<HololiveMemberCard>().ToList(), [ PlayArea.Center ], (_, _) => true,
            question.Quantity, question.Prompt, question.Purpose, question.CanCancel);
        var placed = assigning.Expect(await FieldSelect.Assign(assigning));
        return placed.Select(placement => (CardBase)placement.Card).ToList();
    }

    // Any number of Debuts on the back stage (one zone holding several)
    private async Task<IReadOnlyList<CardBase>> ChooseBackStage(Choosing<CardBase> question)
        => await FieldSelect.PlaceInGroup(question.Offered, PlayArea.Back, question.Minimum, question.Maximum, question.Prompt, question.CanCancel);
}
