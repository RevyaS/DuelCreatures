using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Setup;

/// <summary>
/// The mulligan, on the card selection screen: the hand, each card tagged Hand; tap the cards to redraw (numbered), tap
/// again to keep one, OK. The header says whether the player goes first or second. The game then puts the chosen cards
/// back into the deck. Answers MulliganQuestion.Return.
/// </summary>
public sealed class VanguardMulliganStrategy(VanguardInput input) : CardScreenQuestionStrategy(input.Screens.CardSelect, input.TagOf)
{
    public static class Text
    {
        public static string Title = "Select Cards to Mulligan";
    }

    public override bool Handles(Choosing<CardBase> question) => question.Purpose is MulliganQuestion.Return;

    public override Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question) => Ask(question, Text.Title, input.GoesFirst);
}
