using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>
/// The member that gets a life card as a cheer when one of the player's members is downed, on the field selection
/// screen: the stage enlarged, the life card in the row; drag it onto a member, or tap a member, to select it, then Confirm
/// (as in HololiveCheerStrategy).
/// Answers HololiveKnockDown's question.
/// </summary>
public sealed class HololiveLifeCheerStrategy(HololiveInput input) : QuestionStrategy<CardBase>
{
    public override bool Handles(Choosing<CardBase> question) => question.Purpose is HololiveKnockDown;

    public override async Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question)
    {
        var life = input.PlayArea.Life;
        // The life card to attach is the top one, revealed as it's attached
        IReadOnlyList<CardBase>? row = life.Peek() is { } top ? [ top ] : null;
        return await input.Views.FieldSelect.ConfirmCardOnField(question, input.ShowDetails, row);
    }
}
