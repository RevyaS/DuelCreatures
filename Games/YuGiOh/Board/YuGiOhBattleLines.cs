using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// Draws each YuGiOh battle on the board: a line from the attacking monster to the monster it attacks (marked), or to
/// the defending player's hand for a direct attack, until the battle ends. Both players' attacks, so a bot's are easy
/// to follow. An attack on another target once its own left (ChangeAttackTargetsRequest) is drawn anew. Bound to the session (ArcDriver.BindAll); finds the zones' views through the ArcDriver an ancestor
/// provides, and draws in step with the board.
/// </summary>
public partial class YuGiOhBattleLines : ZoneLinesLayer, IBindable<YuGiOhGameSession>
{
    [Export] public float Speed { get; set; } = 1.6f;
    [Export] public float TextureScale { get; set; } = 0.4f;
    /// <summary>Seconds the board waits once an attack is drawn, so it can be seen (a bot's too).</summary>
    [Export] public float AttackHold { get; set; } = 0.3f;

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

    readonly List<IDisposable> subscriptions = [];

    public void Bind(YuGiOhGameSession session)
    {
        Unbind();
        var presentation = this.DependOn<PresentationContext>();
        var driver = this.DependOn<ArcDriver>();

        // The declared attack, published inside its battle, which holds the zones
        subscriptions.Add(session.EventBus.Subscribe<AttackRequest>(_ =>
        {
            if(session.Actions.Current<YuGiOhBattle>() is not { } battle) return;
            ShowAttack(battle, battle.Attack.Targets);
        }));
        // The battle finds its new target's zone only later: it's looked up here
        subscriptions.Add(session.EventBus.Subscribe<ChangeAttackTargetsRequest>(change =>
        {
            if(change.Battle is not YuGiOhBattle battle) return;
            presentation.Present(Clear);
            ShowAttack(battle, change.NewTargets);
        }));
        // A battle is published once it's over
        subscriptions.Add(session.EventBus.Subscribe<YuGiOhBattle>(_ => presentation.Present(Clear)));

        // No targets: the attack was stopped
        void ShowAttack(YuGiOhBattle battle, IReadOnlyList<AttackTarget> targets)
        {
            if(targets.Count == 0) return;
            var defender = session.PlayAreaOf(battle.Opponent);
            // A direct attack is on the defending player: their hand stands for them
            ICardSpace target = targets.OfType<AttackTarget.Unit>().FirstOrDefault() is { } unit
                && defender.FieldSpaceOf<MonsterZone>(unit.Card) is { } monster ? monster : defender.Hand;
            var (from, to) = (driver.ViewOf(battle.AttackerSpace), driver.ViewOf(target));
            var side = driver.SideOf(session.PlayAreaOf(battle.Player));
            presentation.Present(() => PlayAttack(from, to, Presenter.Animates(side) ? presentation.Presenter.Flights : null));
        }
    }

    /// <summary>
    /// Draws the attack from <paramref name="from"/> on <paramref name="to"/>, its monster lunging on <paramref name="flights"/>
    /// (null: it stays put); the line stays until <see cref="ZoneLinesLayer.Clear"/>.
    /// </summary>
    public async Task PlayAttack(IZoneView from, IZoneView to, CardFlightLayer? flights)
    {
        Draw((Control)from, (Control)to, Speed, TextureScale);
        Target(to);
        await Lunge(from, (Control)to, flights);
        await ToSignal(GetTree().CreateTimer(AttackHold), SceneTreeTimer.SignalName.Timeout);
    }

    // A copy of the attacker turns to face the target, draws back, dashes at it and goes back; the monster shows again after
    private async Task Lunge(IZoneView attacker, Control target, CardFlightLayer? flights)
    {
        if(flights is null || attacker.Displayed.Cards.Count == 0) return;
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

    private void Unbind()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }

    public override void _ExitTree() => Unbind();
}
