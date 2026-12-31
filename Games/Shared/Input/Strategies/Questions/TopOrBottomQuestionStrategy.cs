using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Premade;
using ArC.CardGames.Setup;

/// <summary>
/// Whether a card looked at goes on the top or the bottom of the deck (e.g. Battle Sister, Cocoa): that card on the card
/// prompt screen, a button for each end.
/// </summary>
public sealed class TopOrBottomQuestionStrategy(CardPromptView screen, string top, string bottom) : QuestionStrategy<DeckEnd>
{
    public override bool Handles(Choosing<DeckEnd> question) => question.Purpose is TopOrBottomQuestion;

    public override async Task<IReadOnlyList<DeckEnd>> Answer(Choosing<DeckEnd> question)
        => [ await screen.Confirm([ ((TopOrBottomQuestion)question.Purpose!).Card ], question.Prompt, top, bottom) ? DeckEnd.Top : DeckEnd.Bottom ];
}
