using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;

/// <summary>
/// The Main Phase:
/// <list type="bullet">
/// <item>drag a card from the hand onto a rear-guard circle to call it (onto an occupied one: the unit there is retired);</item>
/// <item>drag a rear-guard onto the other circle of its column to move it there (trading places with the unit there);</item>
/// <item>tap a card for its details, and activate an [ACT] skill there (from the hand or a circle);</item>
/// <item>Next Phase.</item>
/// </list>
/// Only what an offered request (a call: PlayUnitRequest with VanguardCall, SwapRequest, ActivateSkillRequest) uses can be dragged, dropped or activated.
/// </summary>
public sealed class VanguardMainPhaseStrategy(VanguardInput input, Offered offered)
{
    public static class Text
    {
        public static string Play = "Main Phase: drag a card onto a circle to call it, drag a rear-guard to move it, tap a card for its skills";
    }

    public static class Choices
    {
        public static readonly DropChoice Call = new("Call");
        public static readonly DropChoice Move = new("Move");
    }

    VanguardPlayArea PlayArea => input.PlayArea;

    public async Task<Request> Answer()
    {
        using var scope = input.Board.Scope()
            .Activatable(offered.CanActivate)
            .Button(BoardButton.NextPhase)
            .Hint(Text.Play)
            .Drag(PlayArea.Hand, card => offered.Any<PlayUnitRequest>(play => play.Mechanic is VanguardCall && ReferenceEquals(play.Card, card)));
        foreach(var circle in PlayArea.Rearguards) scope.Drop(circle, card => DropChoices(card, circle));
        foreach(var swap in offered.Of<SwapCardsRequest<VanguardCard>>())
        {
            if(swap.First is RearGuard { IsEmpty: false } first) scope.Drag(first, _ => true);
            if(swap.Second is RearGuard { IsEmpty: false } second) scope.Drag(second, _ => true);
        }

        switch(await scope.Next())
        {
            case ButtonPressed:
                input.Presentation.PlaySfx(VanguardSfx.PhaseChangeButton);
                return offered.EndPhase;

            case CardDropped { To: RearGuard circle } drop when ReferenceEquals(drop.Choice, Choices.Call):
                return offered.One<PlayUnitRequest>(play => play.Mechanic is VanguardCall && ReferenceEquals(play.Card, drop.Card) && ReferenceEquals(play.To, circle), "Calling");

            case CardDropped { From: RearGuard from, To: RearGuard to } drop when ReferenceEquals(drop.Choice, Choices.Move):
                // The two circles of the column trade their units
                return offered.One<SwapCardsRequest<VanguardCard>>(swap => Swaps(swap, from, to), "Moving");

            case SkillActivated activated:
                return offered.Activation(activated.Card, activated.From, activated.Skill);

            case var other:
                throw new System.InvalidOperationException($"{nameof(VanguardMainPhaseStrategy)} allowed {other} but doesn't handle it");
        }
    }

    // From the hand: called (onto any circle an offered call has). From a rear-guard: moved, onto its column's other circle
    private IReadOnlyList<DropChoice> DropChoices(CardBase card, RearGuard circle)
    {
        if(offered.Any<PlayUnitRequest>(play => play.Mechanic is VanguardCall && ReferenceEquals(play.Card, card) && ReferenceEquals(play.To, circle))) return [ Choices.Call ];
        bool moves = offered.Any<SwapCardsRequest<VanguardCard>>(swap =>
            (ReferenceEquals(swap.First.Card, card) && ReferenceEquals(swap.Second, circle))
            || (ReferenceEquals(swap.Second.Card, card) && ReferenceEquals(swap.First, circle)));
        return moves ? [ Choices.Move ] : [];
    }

    // The swap trades exactly these two circles, in either order
    private static bool Swaps(SwapCardsRequest<VanguardCard> swap, RearGuard a, RearGuard b)
        => (ReferenceEquals(swap.First, a) && ReferenceEquals(swap.Second, b)) || (ReferenceEquals(swap.First, b) && ReferenceEquals(swap.Second, a));
}
