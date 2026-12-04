using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>
/// The member that gets a life card as a cheer when one of the player's members is downed, on the field selection
/// screen: the stage enlarged, the life card in the row; drag it onto a member, or tap a member to give it the card.
/// Answers HololiveKnockDown's question.
/// </summary>
public sealed class HololiveLifeCheerStrategy(HololiveInput input)
{
    /// <summary>Whether this strategy answers <paramref name="question"/>.</summary>
    public static bool Answers<T>(Choosing<T> question) => question is Choosing<CardInPlay> { Purpose: HololiveKnockDown };

    public async Task<IReadOnlyList<CardInPlay>> Answer(Choosing<CardInPlay> question)
    {
        var life = input.PlayArea.Life;
        // The life card to attach is the top one, revealed as it's attached
        IReadOnlyList<CardBase>? row = life.Peek() is { } top ? [ top ] : null;
        var members = question.Offered.Select(member => member.Card).ToList();
        var picked = await input.Screens.FieldSelect.PickCardsOnField(members, question.Minimum, question.Maximum, question.Prompt, question.CanCancel, row);
        return picked.Select(card => question.Offered.First(member => ReferenceEquals(member.Card, card))).ToList();
    }
}
