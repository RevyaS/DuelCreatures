using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The climax phase by touch, for the turn player: drag a climax from the hand onto the climax zone to play it
/// (**Play**). Only the climaxes ArC offers (PlayAbilityRequest) can be dragged. Next Phase plays none.
/// </summary>
public sealed class WeissSchwarzClimaxPhaseStrategy(WeissSchwarzInput input, ActionChoice offered)
{
    public static class Text
    {
        public static string Climax = "Climax Phase: drag a climax onto the climax zone, or go to the next phase";
        public static readonly DropChoice Play = new("Play");
    }

    public async Task<Request> Answer()
    {
        var area = input.PlayArea;
        using var scope = input.Board.Scope()
            .Drag(area.Hand, card => Plays(card).Any())
            .Drop(area.Climax, card => Plays(card).Any() ? [ Text.Play ] : [])
            .Button(BoardButton.NextPhase)
            .Hint(Text.Climax);

        return await scope.Next() switch
        {
            CardDropped { Card: var card } => Plays(card).First(),
            ButtonPressed => offered.GetSingle<EndPhaseRequest>(),
            var other => throw new System.InvalidOperationException($"{nameof(WeissSchwarzClimaxPhaseStrategy)} allowed {other} but doesn't handle it"),
        };
    }

    private System.Collections.Generic.IEnumerable<PlayAbilityRequest> Plays(ArC.CardGames.Components.CardBase card)
        => offered.WhereOf<PlayAbilityRequest>(play => play.Card.IsSame(card));
}
