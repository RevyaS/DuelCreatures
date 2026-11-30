using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>
/// The cheer step's member, on the field selection screen: the stage enlarged, the cheer deck's top card in the row; drag
/// it onto a member (center, collab or back), or tap a member to give it the row's leftmost card. Answers the
/// HololiveCheerPhase question.
/// </summary>
public sealed class HololiveCheerStrategy(HololiveInput input)
{
    HololivePlayArea PlayArea => input.PlayArea;

    /// <summary>Whether this strategy answers <paramref name="purpose"/>.</summary>
    public static bool Answers(IQuestionPurpose purpose) => purpose is HololiveCheerPhase;

    public async Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question)
    {
        // The cheer to attach is the top of the cheer deck, revealed as it's attached
        IReadOnlyList<CardBase>? cheer = PlayArea.CheerDeck.Cards.Count > 0 ? [ PlayArea.CheerDeck.Peek() ] : null;
        return await input.Screens.FieldSelect.PickCardsOnField(question.Offered, question.Minimum, question.Maximum, question.Prompt, question.CanCancel, cheer);
    }
}
