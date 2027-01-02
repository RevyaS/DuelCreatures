using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Stats;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Flow;
using Godot;

/// <summary>
/// The powers of the battle being fought: a <see cref="BadgeScene"/> (PowerBadge) on the attacker and on each unit it
/// attacks. The battle lines say when they come (<see cref="Read"/>) and leave (<see cref="Clear"/>); in between they follow
/// the powers (guards, triggers), and a unit that is hit counts down to 0. They come together, counting up from 0. Only this changes the numbers: a prompt
/// asks for a preview (<see cref="Preview"/>). Over the board, full size.
/// </summary>
public partial class BattlePowers : Control, IBindable<VanguardGameSession>
{
    [Export] public PackedScene BadgeScene { get; set; } = null!;

    readonly List<IDisposable> subscriptions = [];
    readonly Dictionary<UnitCircle, PowerBadge> badges = new(ReferenceEqualityComparer.Instance);
    // The circles showing a preview, which the game's own numbers don't replace yet
    readonly HashSet<UnitCircle> previewed = new(ReferenceEqualityComparer.Instance);
    VanguardGameSession? session;
    ArcDriver? driver;

    VanguardGameSession Session => session ?? throw new InvalidOperationException($"{GetPath()} shows no game yet");
    ArcDriver Driver => driver ?? throw new InvalidOperationException($"{GetPath()} shows no game yet");

    public void Bind(VanguardGameSession session)
    {
        Unbind();
        if(BadgeScene is null) throw new InvalidOperationException($"{GetPath()}: set {nameof(BadgeScene)} (PowerBadge.tscn)");
        this.session = session;
        driver = this.DependOn<ArcDriver>();
        var presentation = this.DependOn<PresentationContext>();

        subscriptions.Add(session.EventBus.Subscribe<AttackHitEvent>(hit =>
        {
            var (target, animate) = (hit.Target, Animates(hit.Battle));
            presentation.Present(() =>
            {
                if(!badges.TryGetValue(target, out var badge)) return Task.CompletedTask;
                if(animate) SoundCounting(target);
                return badge.Beat(animate);
            });
        }));
        subscriptions.Add(SettledReading.Of(session.EventBus, presentation, ReadChanges, powers =>
        {
            foreach(var (circle, power) in powers) BadgeOf(circle)?.ChangeTo(power);
        }));
    }

    /// <summary>The powers <paramref name="battle"/> starts with, read now: how to show them, all at once.</summary>
    public Func<Task> Read(VanguardBattle battle)
    {
        var (attacker, powers, animate) = (battle.AttackerSpace, PowersOf(battle), Animates(battle));
        var attackerIsOpponents = Driver.SideOf(Session.PlayAreaOf(battle.Player)) == BoardSide.Opponent;
        return async () =>
        {
            Clear();
            // They count together, with one sound
            if(animate && powers.Count > 0) SoundCounting(powers[0].Circle);
            await Task.WhenAll(powers.Select(unit =>
            {
                var opponents = unit.Circle.IsSame(attacker) == attackerIsOpponents;
                return Add(unit.Circle, (Control)Driver.ViewOf(unit.Circle), opponents).Enter(unit.Power, animate);
            }));
        };
    }

    private void SoundCounting(UnitCircle circle) => Driver.ContextFor(Driver.SideHolding((Node)Driver.ViewOf(circle))).PlaySfx(VanguardSfx.PowerCount);

    /// <summary>
    /// Shows <paramref name="circle"/>'s unit with <paramref name="more"/> power than it has: the guards or the trigger picked
    /// for it. Nothing happens for a unit outside the battle. It stands until the game's own numbers come: at its next change,
    /// or once the guard step is over, as the guards are called one by one and the power would count up again with each.
    /// </summary>
    public void Preview(UnitCircle circle, int more)
    {
        previewed.Add(circle);
        BadgeOf(circle)?.ChangeTo(circle.GetOverallPower() + more);
    }

    /// <summary>The badge on <paramref name="circle"/>'s unit; null while it isn't in the battle shown.</summary>
    public PowerBadge? BadgeOf(UnitCircle circle) => badges.GetValueOrDefault(circle);

    /// <summary>Shows no battle any more.</summary>
    public void Clear()
    {
        foreach(var badge in badges.Values) badge.QueueFree();
        badges.Clear();
    }

    private bool Animates(VanguardBattle battle) => Presenter.Animates(Driver.SideOf(Session.PlayAreaOf(battle.Player)));

    private List<(UnitCircle Circle, int Power)> ReadChanges()
    {
        if(VanguardAttackPhase.Guarding(Session.Actions.Windows) is null) previewed.Clear();
        return Session.Actions.CurrentOf<VanguardBattle>() is { } battle
            ? PowersOf(battle).Where(power => !previewed.Contains(power.Circle)).ToList()
            : [];
    }

    private List<(UnitCircle Circle, int Power)> PowersOf(VanguardBattle battle) => new[] { battle.AttackerSpace }.Concat(battle.TargetSpaces)
        .Where(circle => !circle.IsEmpty)
        .Select(circle => (circle, circle.GetOverallPower() + ShieldToCome(battle, circle)))
        .ToList();

    // The game adds the guardians' shields once the guard step is over; they show as each guardian is called
    private int ShieldToCome(VanguardBattle battle, UnitCircle circle)
    {
        var history = Session.History;
        var guardians = ((VanguardPlayArea)Session.PlayAreaOf(battle.Opponent)).GuardZone.CardsInPlay;
        if(history.SinceProcedure(battle).OfType<GuardShieldRequest>().Any(added => added.Target.IsSame(circle))) return 0;
        return guardians.Where(guardian => circle.IsSame(battle.FindCircleProtectedBy(history, guardian.Card)))
            .Sum(guardian => StatService.ValueOf(guardian, VanguardStats.Shield));
    }

    /// <summary>A badge over <paramref name="view"/>, the zone view of <paramref name="circle"/>.</summary>
    private PowerBadge Add(UnitCircle circle, Control view, bool opponents)
    {
        var badge = BadgeScene.Instantiate<PowerBadge>();
        badge.Opponent = opponents;
        badge.Hide();
        AddChild(badge);
        Place(badge, view);
        badges[circle] = badge;
        return badge;
    }

    // As seen on screen: the opponent's zones are turned around
    private void Place(PowerBadge badge, Control view)
    {
        var toLocal = GetGlobalTransform().AffineInverse() * view.GetGlobalTransform();
        badge.PlaceOn(toLocal * new Rect2(Vector2.Zero, view.Size));
    }

    /// <summary>Puts the badges back on their units, after the board's circles moved.</summary>
    public void FollowCircles()
    {
        foreach(var (circle, badge) in badges) Place(badge, (Control)Driver.ViewOf(circle));
    }

    private void Unbind()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }

    public override void _ExitTree() => Unbind();
}
