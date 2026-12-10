using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Setup;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// Weiss Schwarz's pick of cards, by where they are: characters on the stage (either player's) on the field selection
/// screen, by their positions; anything else (hand, deck, waiting room, clock, level, stock, or several places at once)
/// on the card selection screen, each card tagged with where it is. The mulligan is the card selection screen with the
/// hand, saying whether the player goes first or second.
/// </summary>
public sealed class WeissSchwarzCardSelection(WeissSchwarzInput input) : ScreenCardSelection(input.Screens.CardSelect)
{
    public static class Text
    {
        public static string Mulligan = "Tap the cards to put back and redraw, then OK";
    }

    public override bool Handles(Choosing<CardBase> question) => true;

    public override async Task<IReadOnlyList<CardBase>> Choose(Choosing<CardBase> question)
    {
        if(question.Offered.Count == 0) return [];
        if(question.Purpose is MulliganQuestion.Return) return await Ask(question, Text.Mulligan, input.GoesFirst);
        if(question.Offered.All(OnStage))
        {
            return await input.Screens.FieldSelect.PickCardsOnField(question.Offered, question.Minimum, question.Maximum, question.Prompt, question.CanCancel);
        }
        return await Ask(question, question.Prompt);
    }

    private bool OnStage(CardBase card)
        => new[] { input.PlayArea, input.OpponentPlayArea }.Any(area => area.StagePositions.Any(stage => ReferenceEquals(stage.InPlay?.Card, card)));

    protected override CardTag TagOf(CardBase card)
        => input.CardTags.For(card, input.PlayArea) ?? input.CardTags.For(card, input.OpponentPlayArea)
            ?? throw new InvalidOperationException($"{card.Name} was offered to pick, but no place of either play area holds it");
}
