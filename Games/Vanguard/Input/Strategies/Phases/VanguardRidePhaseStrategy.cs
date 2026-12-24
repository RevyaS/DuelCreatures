using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;

/// <summary>
/// The Ride Phase: drag a card from the hand onto the vanguard to ride it (only cards an offered ride (PlayUnitRequest with VanguardRide) has can be
/// dragged), or Next Phase not to ride.
/// </summary>
public sealed class VanguardRidePhaseStrategy(VanguardInput input, ActionChoice offered)
{
    public static class Text
    {
        public static string Ride = "Ride Phase: drag a card onto your vanguard to ride, or Next Phase";
    }

    public static class Choices
    {
        public static readonly DropChoice Ride = new("Ride");
    }

    VanguardPlayArea PlayArea => input.PlayArea;

    public async Task<Request> Answer()
    {
        using var scope = input.Board.Scope()
            .Drag(PlayArea.Hand, CanRide)
            .Drop(PlayArea.Vanguard, card => CanRide(card) ? [ Choices.Ride ] : [])
            .Button(BoardButton.NextPhase)
            .Hint(Text.Ride);

        switch(await scope.Next())
        {
            case CardDropped drop:
                return offered.GetSingle<PlayUnitRequest>(ride => ride.Mechanic is VanguardRide && ride.Card.IsSame(drop.Card));
            case ButtonPressed:
                return offered.GetSingle<EndPhaseRequest>();
            case var other:
                throw new System.InvalidOperationException($"{nameof(VanguardRidePhaseStrategy)} allowed {other} but doesn't handle it");
        }
    }

    private bool CanRide(CardBase card) => offered.Contains<PlayUnitRequest>(ride => ride.Mechanic is VanguardRide && ride.Card.IsSame(card));
}
