using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.YuGiOh;

/// <summary>
/// The Battle Phase by touch, for the turn player: drag from a monster that can attack onto the monster to attack, or
/// onto the opponent's hand for a direct attack. Only a target an offered attack names shows the line and its marker;
/// let go anywhere else, nothing happens. Next Phase ends the Battle Phase. When the attacked monster left before the
/// battle was fought (<see cref="AnswerNewTarget"/>), the same drag picks what the attacker attacks instead.
/// </summary>
public sealed class YuGiOhBattlePhaseStrategy(YuGiOhInput input, ActionChoice offered)
{
    public static class Text
    {
        public static string Attack = "Battle Phase: drag a monster onto the one to attack, or onto your opponent's hand to attack directly";
        /// <summary>{0}: the attacking monster.</summary>
        public static string NewTarget = "The attacked monster is gone: drag {0} onto a new one, or onto your opponent's hand to attack directly. Confirm to stop the attack";
    }

    public Task<Request> Answer() => Attack(BoardButton.NextPhase, Text.Attack, offered.GetSingle<EndPhaseRequest>());

    /// <summary>What the attacker of <paramref name="battle"/> attacks now, or a pass: the attack stops.</summary>
    public Task<Request> AnswerNewTarget(YuGiOhBattle battle)
        => Attack(BoardButton.Confirm, string.Format(Text.NewTarget, battle.Attack.Attacker.Card.Name), offered.GetSingle<PassRequest>());

    private async Task<Request> Attack(BoardButton decline, string hint, Request declined)
    {
        using var scope = input.Board.Scope().Button(decline).Hint(hint);
        var attackers = offered.OfType<AttackRequest>()
            .Select(attack => input.PlayArea.FieldSpaceOf<MonsterZone>(attack.Attacker))
            .OfType<MonsterZone>()
            .Distinct(ReferenceEqualityComparer.Instance).Cast<MonsterZone>().ToList();
        // The monsters that can still attack float; one that attacked is set down
        scope.Lift(attackers);
        foreach(var attacker in attackers)
        {
            scope.Aim(attacker, target => AttackOn(attacker, target) is not null);
        }

        return await scope.Next() switch
        {
            Aimed { From: MonsterZone attacker } aim => AttackOn(attacker, aim.Target)
                ?? throw new System.InvalidOperationException($"{aim} matches no offered attack. Offered: {offered}"),
            ButtonPressed => declined,
            var other => throw new System.InvalidOperationException($"{nameof(YuGiOhBattlePhaseStrategy)} allowed {other} but doesn't handle it"),
        };
    }

    // The offered attack of the attacker on the target: the monster in a zone, or the opponent's hand for a direct attack
    private AttackRequest? AttackOn(MonsterZone attacker, AimTarget target) => target switch
    {
        ZoneTarget { Zone: MonsterZone monster } => offered.OfType<AttackRequest>()
            .FirstOrDefault(attack => Holds(attacker, attack.Attacker) && attack.UnitTargets.Any(unit => Holds(monster, unit))),
        ZoneTarget { Zone: var zone } when zone.IsSame(input.OpponentPlayArea.Hand) => offered.OfType<AttackRequest>()
            .FirstOrDefault(attack => Holds(attacker, attack.Attacker) && attack.IsDirect),
        _ => null,
    };

    private static bool Holds(MonsterZone zone, ArC.CardGames.Components.CardInPlay inPlay) => zone.InPlay.IsSame(inPlay);
}
