using System.Threading.Tasks;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Whether to use the trigger of a life card just lost. ArC asks while the card is still in the life; the board first shows
/// it leaving, turned over to <paramref name="shownAt"/>, and only then is it asked: <paramref name="useText"/> |
/// <paramref name="toHandText"/>. It stays there until it goes on, to the hand or wherever its trigger sends it.
/// </summary>
public sealed class OnePieceTriggerStrategy(OnePieceInput input, CardSlot shownAt, string useText, string toHandText) : IConfirmationStrategy
{
    public bool Handles(Confirmation question) => question.Purpose is UseTriggerQuestion;

    public async Task<bool> Answer(Confirmation question)
    {
        var card = ((UseTriggerQuestion)question.Purpose).Card;
        await TakeFromLife(card);
        return await input.Views.CardPrompt.Confirm([ card ], question.Prompt, useText, toHandText);
    }

    private async Task TakeFromLife(OnePieceCard card)
    {
        var presenter = input.Player.Presenter;
        if(presenter.Flights is not { } flights) return;
        var life = input.ViewOf(input.PlayArea.Life);
        var to = shownAt.GetCardTransform(null);
        var taken = new StandIn(flights, card, life.GetCardTransform(card), faceUp: false, life.Sleeve, life.FindCardNode(card));
        try
        {
            await flights.Travel(taken.Copy, life.GetCardTransform(card), () => to, PresentationConfig.TimingOf(OnePieceMoves.LifeToHand));
            await flights.Flip(taken.Copy, faceUp: true);
        }
        finally
        {
            // Its next move starts from here, and takes the copy away
            presenter.Sightings.Park(card, to, taken.Dispose);
        }
    }
}
