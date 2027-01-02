using System;

/// <summary>
/// How one card is picked on the field where the player reads the cards first: a tap selects a card, tagged
/// <paramref name="SelectedText"/>, and shows its details (<paramref name="Read"/>); a tap on another moves the tag; the button
/// reading <paramref name="ConfirmText"/> answers.
/// </summary>
public sealed record SelectThenConfirm(string SelectedText, string ConfirmText, Action<CardDetail> Read);
