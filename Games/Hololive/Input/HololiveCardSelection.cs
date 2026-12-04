using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>
/// Hololive's pick of cards a skill asks for, by where they are: members on the stage (either player's) on the field
/// selection screen, by their positions; anything else (hand, deck or its top cards looked at, archive, attached cards,
/// or several places at once) on the card selection screen, each card tagged with where it is.
/// </summary>
public sealed class HololiveCardSelection(HololiveInput input) : ScreenCardSelection(input.Screens.CardSelect)
{
    public override bool Handles(Choosing<CardBase> question) => true;

    public override async Task<IReadOnlyList<CardBase>> Choose(Choosing<CardBase> question)
    {
        if(question.Offered.Count == 0) return [];
        if(question.Offered.All(OnStage))
        {
            return await input.Screens.FieldSelect.PickCardsOnField(question.Offered, question.Minimum, question.Maximum, question.Prompt, question.CanCancel);
        }
        return await Ask(question, question.Prompt);
    }

    private bool OnStage(CardBase card)
        => new[] { input.PlayArea, input.OpponentPlayArea }.Any(area => Refs.Has(area.MembersOnStage, card));

    protected override CardTag TagOf(CardBase card)
        => input.CardTags.For(card, input.PlayArea) ?? input.CardTags.For(card, input.OpponentPlayArea)
            ?? throw new InvalidOperationException($"{card.Name} was offered to pick, but no place of either play area holds it");
}
