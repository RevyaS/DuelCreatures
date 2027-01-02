using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>
/// The cheer step's member, on the field selection screen: the stage enlarged, the cheer deck's top card in the row; drag
/// it onto a member (center, collab or back), or tap a member, to select it; a tap shows its details too (what its arts
/// cost). Confirm gives it the cheer. Answers the HololiveCheerPhase question.
/// </summary>
public sealed class HololiveCheerStrategy(HololiveInput input) : QuestionStrategy<CardBase>
{
    HololivePlayArea PlayArea => input.PlayArea;

    public override bool Handles(Choosing<CardBase> question) => question.Purpose is HololiveCheerPhase;

    public override async Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question)
    {
        // The cheer to attach is the top of the cheer deck, revealed as it's attached
        IReadOnlyList<CardBase>? cheer = PlayArea.CheerDeck.Cards.Count > 0 ? [ PlayArea.CheerDeck.Peek() ] : null;
        return await input.Views.FieldSelect.ConfirmCardOnField(question, input.ShowDetails, cheer);
    }
}
