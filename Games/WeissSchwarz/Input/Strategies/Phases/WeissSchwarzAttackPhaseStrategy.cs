using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The attack phase by touch, for the turn player: tap a center character that can attack and pick its attack in the
/// bubble pointing at it (Direct, Side, Front), or drag from it onto the position across from it. With a character there, the position splits into Side (above) and Front (below); empty, the whole
/// position is Direct. Only the attacks ArC offers show. Let go anywhere else, nothing happens. Next Phase ends it.
/// </summary>
public sealed class WeissSchwarzAttackPhaseStrategy(WeissSchwarzInput input, ActionChoice offered)
{
    public static class Text
    {
        public static string Attack = "Attack Phase: tap a center character and pick its attack, or drag it onto the one across from it";
        public static readonly DropChoice Front = new("Front");
        public static readonly DropChoice Side = new("Side");
        public static readonly DropChoice Direct = new("Direct");
        public static readonly CardCommand FrontAttack = new("Front attack");
        public static readonly CardCommand SideAttack = new("Side attack");
        public static readonly CardCommand DirectAttack = new("Direct attack");
    }

    // The bubble's buttons, in order, and the attack each declares (the same as letting a drag go on that choice)
    static readonly (CardCommand Command, DropChoice Choice)[] commands =
        [ (Text.DirectAttack, Text.Direct), (Text.SideAttack, Text.Side), (Text.FrontAttack, Text.Front) ];

    public async Task<Request> Answer()
    {
        using var scope = input.Board.Scope().Button(BoardButton.NextPhase).Hint(Text.Attack);
        var attackers = input.PlayArea.CenterPositions
            .Where(center => offered.OfType<AttackRequest>().Any(attack => Holds(center, attack)))
            .ToList();
        // The characters that can still attack float; one that attacked is set down
        scope.Lift(attackers);
        foreach(var attacker in attackers) scope.Aim(attacker, target => ChoicesOn(attacker, target)).Cards(attacker);
        scope.Commands((_, from) => attackers.FirstOrDefault(attacker => attacker.IsSame(from)) is { } attacker
            ? commands.Where(entry => Attack(attacker, entry.Choice) is not null).Select(entry => entry.Command)
            : []);

        IGesture gesture;
        // A tap opens the bubble, or moves it to another attacker
        while((gesture = await scope.Next()) is CardClicked tapped) input.ShowBubble(tapped.Card, tapped.Zone);
        input.HideBubble();
        return gesture switch
        {
            CommandPressed { From: CenterStage attacker, Command: var command } => Attack(attacker, commands.Single(entry => ReferenceEquals(entry.Command, command)).Choice)
                ?? throw new System.InvalidOperationException($"{attacker.InPlay} has no offered {command}. Offered: {offered}"),
            Aimed { From: CenterStage attacker, Choice: { } choice } => Attack(attacker, choice)
                ?? throw new System.InvalidOperationException($"{attacker.InPlay} has no offered {choice} attack. Offered: {offered}"),
            ButtonPressed => offered.GetSingle<EndPhaseRequest>(),
            var other => throw new System.InvalidOperationException($"{nameof(WeissSchwarzAttackPhaseStrategy)} allowed {other} but doesn't handle it"),
        };
    }

    // Side above Front, as the box shows them; Direct alone
    private IReadOnlyList<DropChoice> ChoicesOn(CenterStage attacker, AimTarget target)
    {
        if(target is not ZoneTarget { Zone: var zone } || !zone.IsSame(input.PlayArea.Opposite(attacker, input.OpponentPlayArea))) return [];
        return new[] { Text.Side, Text.Front, Text.Direct }.Where(choice => Attack(attacker, choice) is not null).ToList();
    }

    private AttackRequest? Attack(CenterStage attacker, DropChoice choice)
    {
        var attacks = offered.WhereOf<AttackRequest>(attack => Holds(attacker, attack));
        return choice.IsSame(Text.Front) ? attacks.OfType<FrontAttackRequest>().FirstOrDefault()
            : choice.IsSame(Text.Side) ? attacks.OfType<SideAttackRequest>().FirstOrDefault()
            : choice.IsSame(Text.Direct) ? attacks.OfType<DirectAttackRequest>().FirstOrDefault()
            : null;
    }

    private static bool Holds(CenterStage center, AttackRequest attack) => center.InPlay.IsSame(attack.Attacker);
}
