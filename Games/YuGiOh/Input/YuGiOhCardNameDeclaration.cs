using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// "Declare 1 card name" (ArC's <c>Choosing&lt;CardName&gt;</c>, e.g. Crossout Designator): one card per offered name on the
/// card selection screen, with its name filter (type to narrow the list); the picked card's name answers.
/// </summary>
public sealed class YuGiOhCardNameDeclaration(YuGiOhInput input)
{
    public async Task<IReadOnlyList<CardName>> Answer(Choosing<CardName> question)
    {
        var known = input.PlayArea.ZonesByName.Values.Concat(input.OpponentPlayArea.ZonesByName.Values)
            .SelectMany(CardsIn)
            .ToList();
        var cards = question.Offered
            .Select(name => known.FirstOrDefault(card => card.Name == name.Value)
                ?? throw new InvalidOperationException($"No card named {name} is in either play area to show for \"{question.Prompt}\""))
            .ToList();

        var picked = await input.Screens.CardSelect.ChooseCards(new CardSelectRequest(cards, question.Minimum, question.Maximum,
            question.Prompt, question.CanCancel,
            card => input.CardTags.For(card, input.PlayArea) ?? input.CardTags.For(card, input.OpponentPlayArea),
            Filterable: true));
        return picked.Select(CardName.Of).ToList();
    }

    private static IEnumerable<CardBase> CardsIn(ICardSpace zone) => zone switch
    {
        ISingleSpace single => single.Card is { } card ? [ card ] : [],
        GroupSpace group => group.Cards,
        _ => [],
    };
}
