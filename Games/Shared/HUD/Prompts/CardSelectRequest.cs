using System;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// What a CardSelectScreen asks: <paramref name="Question"/>, its cards in the order offered, with
/// <paramref name="Hint"/> as the prompt. <paramref name="TagOf"/> gives each card's location tag;
/// <paramref name="FacingOf"/>, when set, how a card will face, given whether it's picked (counter blast / charge).
/// <paramref name="GoesFirst"/>, when set (the
/// mulligan), shows whether the player goes first or second.
/// </summary>
public sealed record CardSelectRequest(
    Choosing<CardBase> Question,
    string Hint,
    Func<CardBase, CardTag?> TagOf,
    Func<CardBase, bool, FacingMark>? FacingOf = null,
    bool? GoesFirst = null,
    bool Filterable = false);
