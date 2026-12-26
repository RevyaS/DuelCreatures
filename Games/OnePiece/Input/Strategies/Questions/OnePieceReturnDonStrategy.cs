using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Setup;

/// <summary>
/// DON!! given to cards, to return (a cost): each tap on a card takes one of its DON!!, on the enlarged field
/// (<see cref="GivenDonPickingStrategy"/>). Not asked when they must all be returned.
/// </summary>
public sealed class OnePieceReturnDonStrategy(OnePieceInput input) : QuestionStrategy<CardBase>
{
    public override bool Handles(Choosing<CardBase> question)
        => question.Offered.All(card => card is OnePieceDonCard) && question.Offered.Any(don => HolderOf(don) is not null)
            && question.Offered.All(don => HolderOf(don) is not null || input.PlayArea.DonArea.Cards.ContainsSame(don));

    public override Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question) => question.Minimum == question.Offered.Count
        ? Task.FromResult(question.Offered)
        : input.Views.FieldSelect.Ask(new GivenDonPickingStrategy(question, input.PlayArea, input.ViewOf, HolderOf));

    private CardInPlay? HolderOf(CardBase don)
        => input.PlayArea.UnitsInPlay.FirstOrDefault(unit => unit.Attached(OnePieceAttachments.Dons).Cards.ContainsSame(don));
}
