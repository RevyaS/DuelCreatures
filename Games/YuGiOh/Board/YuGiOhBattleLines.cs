using System.Threading.Tasks;
using Godot;

/// <summary>YuGiOh's battle lines (see BattleLines): the attacking monster also lunges at what it attacks.</summary>
public partial class YuGiOhBattleLines : BattleLines
{
    /// <summary>
    /// The attacking monster lunges at what it attacks once the line is drawn: it turns to face it while drawing back
    /// (<see cref="LungeWindBack"/>) in this many seconds, waits <see cref="LungePause"/>, dashes most of the way there
    /// (<see cref="LungeReach"/>) in <see cref="LungeDashTime"/>, and goes back in <see cref="LungeReturnTime"/>.
    /// </summary>
    [Export] public float LungeWindBackTime { get; set; } = 0.3f;
    /// <summary>Seconds the monster stays drawn back before it dashes.</summary>
    [Export] public float LungePause { get; set; } = 0.12f;
    /// <summary>Seconds the dash takes: short, so it strikes.</summary>
    [Export] public float LungeDashTime { get; set; } = 0.1f;
    /// <summary>Seconds it takes to go back where it rests.</summary>
    [Export] public float LungeReturnTime { get; set; } = 0.25f;
    /// <summary>How far the monster draws back before it dashes, in its own heights.</summary>
    [Export] public float LungeWindBack { get; set; } = 0.15f;
    /// <summary>How far the dash goes, as a ratio of the way to what it attacks.</summary>
    [Export] public float LungeReach { get; set; } = 0.7f;
    /// <summary>How big the monster grows while it lunges.</summary>
    [Export] public float LungeScale { get; set; } = 1.15f;

    // A copy of the attacker turns to face the target, draws back, dashes at it and goes back; the monster shows again after
    protected override async Task Strike(ShownAttack attack)
    {
        var (attacker, target) = (attack.From, (Control)attack.Targets[0]);
        if(attack.Flights is not { } flights || attacker.Displayed.Cards.Count == 0) return;
        var shown = attacker.Displayed.Cards[0];
        var node = attacker.FindCardNode(shown.Card);
        if(node is null) return;

        var rest = node.GetGlobalTransform();
        var size = SizeConstants.CardDefaultSize;
        var center = rest * (size / 2);
        var toTarget = YuGiOhActivations.CenterOf(target) - center;
        var height = rest.Y.Length() * size.Y;
        if(toTarget == Vector2.Zero || height <= 0) return;

        // The card's top towards the target
        var up = -rest.Y.Normalized();
        var facing = Mathf.RadToDeg(up.AngleTo(toTarget));
        var away = -toTarget.Normalized() * LungeWindBack;
        var reach = toTarget * LungeReach / height;
        var drawnBack = new CardPose(1, Lift: away, RotationDeg: facing, Scale: LungeScale);
        var struck = new CardPose(1, Lift: reach, RotationDeg: facing, Scale: LungeScale);

        using var standIn = new StandIn(flights, shown.Card, rest, node.IsFront, node.SleeveInfo, node);
        var copy = standIn.Copy;
        // Drawing back eases out (slows as it gets there), the dash eases in (fastest as it hits)
        await flights.PlayPoses(copy, () => rest, new(new(LungeWindBackTime, Easing.EaseOut), CardPose.Rest, drawnBack));
        await flights.Wait(LungePause);
        await flights.PlayPoses(copy, () => rest, new(new(LungeDashTime, Easing.EaseIn), drawnBack with { At = 0 }, struck));
        await flights.PlayPoses(copy, () => rest, new(new(LungeReturnTime, Easing.EaseInOut), struck with { At = 0 }, CardPose.Rest with { At = 1 }));
    }
}
