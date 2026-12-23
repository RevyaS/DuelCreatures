using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Setup;

/// <summary>The mulligan: the hand on the card selection screen, saying whether the player goes first or second.</summary>
public sealed class WeissSchwarzMulliganStrategy(WeissSchwarzInput input) : CardScreenQuestionStrategy(input.Screens.CardSelect, input.TagOf)
{
    public static class Text
    {
        public static string Hint = "Tap the cards to put back and redraw, then OK";
    }

    public override bool Handles(Choosing<CardBase> question) => question.Purpose is MulliganQuestion.Return;
    public override Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question) => Ask(question, Text.Hint, input.GoesFirst);
}
