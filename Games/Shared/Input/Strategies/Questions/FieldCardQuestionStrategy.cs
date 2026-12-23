using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// Cards that are all on the field, where a zone may hold several (e.g. a back stage): the cards themselves are tapped on
/// the enlarged field. <paramref name="onField"/>: whether a card is there.
/// </summary>
public sealed class FieldCardQuestionStrategy(FieldSelectScreen screen, Func<CardBase, bool> onField) : QuestionStrategy<CardBase>
{
    public override bool Handles(Choosing<CardBase> question) => question.Offered.All(onField);
    public override Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question) => screen.PickCardsOnField(question);
}
