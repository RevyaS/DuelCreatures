using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The attack phase by touch, for the turn player: drag from a center character that can attack onto the position
/// across from it. With a character there, the position splits into Side (above) and Front (below); empty, the whole
/// position is Direct. Only the attacks ArC offers show. Let go anywhere else, nothing happens. Next Phase ends it.
/// </summary>
public sealed class WeissSchwarzAttackPhaseStrategy(WeissSchwarzInput input, Offered offered)
{
    public static class Text
    {
        public static string Attack = "Attack Phase: drag a center character onto the one across from it";
        public static readonly DropChoice Front = new("Front");
        public static readonly DropChoice Side = new("Side");
        public static readonly DropChoice Direct = new("Direct");
    }

    public async Task<Request> Answer()
    {
        using var scope = input.Board.Scope().Button(BoardButton.NextPhase).Hint(Text.Attack);
        var attackers = input.PlayArea.CenterPositions
            .Where(center => offered.Of<AttackRequest>().Any(attack => Holds(center, attack)))
            .ToList();
        // The characters that can still attack float; one that attacked is set down
        scope.Lift(attackers);
        foreach(var attacker in attackers) scope.Aim(attacker, target => ChoicesOn(attacker, target));

        return await scope.Next() switch
        {
            Aimed { From: CenterStage attacker, Choice: { } choice } => Attack(attacker, choice)!,
            _ => offered.EndPhase,
        };
    }

    // Side above Front, as the box shows them; Direct alone
    private IReadOnlyList<DropChoice> ChoicesOn(CenterStage attacker, AimTarget target)
    {
        if(target is not ZoneTarget { Zone: var zone } || !ReferenceEquals(zone, input.PlayArea.Opposite(attacker, input.OpponentPlayArea))) return [];
        return new[] { Text.Side, Text.Front, Text.Direct }.Where(choice => Attack(attacker, choice) is not null).ToList();
    }

    private AttackRequest? Attack(CenterStage attacker, DropChoice choice)
    {
        var attacks = offered.Of<AttackRequest>().Where(attack => Holds(attacker, attack));
        return ReferenceEquals(choice, Text.Front) ? attacks.OfType<FrontAttackRequest>().FirstOrDefault()
            : ReferenceEquals(choice, Text.Side) ? attacks.OfType<SideAttackRequest>().FirstOrDefault()
            : ReferenceEquals(choice, Text.Direct) ? attacks.OfType<DirectAttackRequest>().FirstOrDefault()
            : null;
    }

    private static bool Holds(CenterStage center, AttackRequest attack) => ReferenceEquals(center.InPlay, attack.Attacker);
}
