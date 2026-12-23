using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;

/// <summary>
/// A Yes or No question from a card (e.g. Exosister Pax's "Special Summon it?"): the cards it's about on the card prompt
/// screen, or the card asking when it names none. "Use this skill?" stays the swipe-up picker's.
/// </summary>
public sealed class YuGiOhCardConfirmationStrategy(CardPromptScreen screen) : IConfirmationStrategy
{
    public static class Text
    {
        public static string Yes = "Yes";
        public static string No = "No";
    }

    public bool Handles(Confirmation question) => question.Purpose is not ActivateSkillRequest && CardsOf(question).Count > 0;
    public Task<bool> Answer(Confirmation question) => screen.Confirm(CardsOf(question), question.Prompt, Text.Yes, Text.No);

    private static IReadOnlyList<CardBase> CardsOf(Confirmation question)
        => question.Cards.Count > 0 ? question.Cards : question.Source is { } source ? [ source ] : [];
}
