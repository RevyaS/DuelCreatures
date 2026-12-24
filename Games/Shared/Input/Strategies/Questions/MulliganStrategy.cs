using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// The mulligan, on the card selection screen: the hand, each card tagged with where it is; tap the cards to redraw
/// (numbered), tap again to keep one, OK. The header says whether the player goes first or second
/// (<paramref name="goesFirst"/>, read when asked: it isn't decided before the game starts). The game then puts the
/// chosen cards back into the deck. Answers MulliganQuestion.Return.
/// </summary>
public sealed class MulliganStrategy(CardSelectView screen, Func<CardBase, CardTag?> tagOf, string hint, Func<bool> goesFirst)
    : CardSelectQuestionStrategy(screen, tagOf)
{
    public override bool Handles(Choosing<CardBase> question) => question.Purpose is MulliganQuestion.Return;

    public override Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question) => Ask(question, hint, goesFirst());
}
