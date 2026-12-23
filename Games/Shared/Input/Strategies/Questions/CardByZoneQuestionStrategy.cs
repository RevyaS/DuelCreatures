using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// Cards that are all on the field, each alone in its zone: picked by their zones on the enlarged field.
/// <paramref name="zoneOf"/>: the zone on the field holding a card, null when it's anywhere else.
/// </summary>
public sealed class CardByZoneQuestionStrategy(FieldSelectScreen screen, Func<CardBase, ICardSpace?> zoneOf) : QuestionStrategy<CardBase>
{
    public override bool Handles(Choosing<CardBase> question) => question.Offered.All(card => zoneOf(card) is not null);

    public override async Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question)
    {
        var zones = await screen.ChooseZones(question.ShownAs(card => zoneOf(card)!));
        return zones.Select(zone => question.Offered.First(card => zoneOf(card).IsSame(zone))).ToList();
    }
}
