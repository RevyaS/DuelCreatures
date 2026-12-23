using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;

/// <summary>"Redraw your hand?": the hand on the card prompt screen, with <paramref name="redrawText"/> | <paramref name="keepText"/>.</summary>
public sealed class HololiveRedrawStrategy(HololiveInput input, string redrawText, string keepText) : IConfirmationStrategy
{
    public bool Handles(Confirmation question) => question.Purpose is HololiveMulliganQuestion.Redraw;
    public Task<bool> Answer(Confirmation question)
        => input.CardPrompt.Confirm(input.PlayArea.Hand.Cards.ToList(), question.Prompt, redrawText, keepText, input.GoesFirst);
}
