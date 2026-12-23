using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// Cards on the card selection screen, each tagged with where it is (<paramref name="tagOf"/>: the game's tags). As it is,
/// it takes any cards, with the question's own prompt: the last of a game's card strategies. One for a particular pick
/// (a mulligan, a cost) derives from it and says which questions it handles, its hint, and what marks the cards.
/// </summary>
public class CardScreenQuestionStrategy(CardSelectScreen screen, Func<CardBase, CardTag?> tagOf) : QuestionStrategy<CardBase>
{
    public override Task<IReadOnlyList<CardBase>> Answer(Choosing<CardBase> question) => Ask(question, question.Prompt);

    /// <summary>The indicator over <paramref name="card"/>, picked or not: how it will face once answered. None by default.</summary>
    protected virtual FacingMark FacingOf(CardBase card, bool picked) => FacingMark.None;

    /// <summary>
    /// Asks <paramref name="question"/> with <paramref name="hint"/> as its prompt; <paramref name="goesFirst"/>, when set
    /// (the mulligan), shows whether the player goes first or second.
    /// </summary>
    protected Task<IReadOnlyList<CardBase>> Ask(Choosing<CardBase> question, string hint, bool? goesFirst = null)
        => screen.ChooseCards(new CardSelectRequest(question, hint, TagOf, FacingOf, goesFirst));

    private CardTag TagOf(CardBase card)
        => tagOf(card) ?? throw new InvalidOperationException($"{card.Name} was offered to pick, but no place of either play area holds it");
}
