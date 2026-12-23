using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;

/// <summary>
/// A summon to pick (e.g. Cyberdark World's "Normal Summon 1 'Cyberdark' monster"): its monster on the card selection
/// screen, one card per monster; the monster picked stands for its first offered summon.
/// </summary>
public sealed class YuGiOhPlayUnitStrategy(YuGiOhInput input) : QuestionStrategy<PlayUnitRequest>
{
    readonly CardScreenQuestionStrategy cards = new(input.Screens.CardSelect, input.TagOf);

    public override async Task<IReadOnlyList<PlayUnitRequest>> Answer(Choosing<PlayUnitRequest> question)
    {
        var firsts = question.Offered.DistinctBy(play => (object)play.Card, ReferenceEqualityComparer.Instance).ToList();
        var picked = await cards.Answer((question with { Offered = firsts }).ShownAs<CardBase>(play => play.Card));
        return picked.Select(card => firsts.First(play => play.Card.IsSame(card))).ToList();
    }
}
