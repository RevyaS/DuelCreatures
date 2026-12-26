using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Premade;
using ArC.CardGames.Setup;

/// <summary>Whether to redraw the starting hand: the hand on the card prompt screen, with <paramref name="redrawText"/> | <paramref name="keepText"/>.</summary>
public sealed class OnePieceRedrawStrategy(OnePieceInput input, string redrawText, string keepText) : IConfirmationStrategy
{
    public bool Handles(Confirmation question) => question.Purpose is RedrawHandQuestion;
    public Task<bool> Answer(Confirmation question)
        => input.Views.CardPrompt.Confirm(input.PlayArea.Hand.Cards.ToList(), question.Prompt, redrawText, keepText, input.GoesFirst);
}
