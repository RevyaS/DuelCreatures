using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Flow;
using Godot;

/// <summary>
/// The powers of the battle being fought: once an attack is declared, a <see cref="BadgeScene"/> (PowerBadge) on the attacker,
/// then one on each unit it attacks. They follow the powers (guards, triggers), a unit that is hit counts down to 0, and
/// they leave as the battle ends. Over the board, full size, and before its battle lines in the scene: the powers show first.
/// </summary>
public partial class BattlePowers : Control, IBindable<GameSession>
{
    [Export] public PackedScene BadgeScene { get; set; } = null!;
    /// <summary>Where a badge's middle goes on its unit's circle, as seen on screen: 0,0 its top left, 1,1 its bottom right.</summary>
    [Export] public Vector2 Place { get; set; } = new(0.5f, 0.4f);

    readonly List<IDisposable> subscriptions = [];
    readonly Dictionary<UnitCircle, PowerBadge> badges = new(ReferenceEqualityComparer.Instance);
    // The game's battle, ahead of the badges shown
    VanguardBattle? current;

    public void Bind(GameSession session)
    {
        Unbind();
        if(BadgeScene is null) throw new InvalidOperationException($"{GetPath()}: set {nameof(BadgeScene)} (PowerBadge.tscn)");
        var presentation = this.DependOn<PresentationContext>();
        var driver = this.DependOn<ArcDriver>();

        // Published inside its battle, boost included
        subscriptions.Add(session.EventBus.Subscribe<AttackRequest>(_ => Start(session.Actions.Current<VanguardBattle>())));
        subscriptions.Add(session.EventBus.Subscribe<ChangeAttackTargetsRequest>(change => Start(change.Battle as VanguardBattle)));
        subscriptions.Add(session.EventBus.Subscribe<AttackHitEvent>(hit =>
        {
            var (target, animate) = (hit.Target, Animates(hit.Battle));
            presentation.Present(() => badges.TryGetValue(target, out var badge) ? badge.Beat(animate) : Task.CompletedTask);
        }));
        // A battle is published once it's over
        subscriptions.Add(session.EventBus.Subscribe<Battle>(_ =>
        {
            current = null;
            presentation.Present(Clear);
        }));
        subscriptions.Add(SettledReading.Of(session.EventBus, presentation, () => PowersOf(current), powers =>
        {
            foreach(var (circle, power) in powers)
            {
                if(badges.TryGetValue(circle, out var badge)) badge.ChangeTo(power);
            }
        }));

        bool Animates(VanguardBattle battle) => Presenter.Animates(driver.SideOf(session.PlayAreaOf(battle.Player)));

        // Read now: by the time it's shown, the game may be further
        void Start(VanguardBattle? battle)
        {
            current = battle;
            if(battle is null) return;
            var (attacker, targets) = (battle.AttackerSpace, battle.TargetSpaces.ToList());
            var (powers, animate) = (PowersOf(battle), Animates(battle));
            var attackerIsOpponents = driver.SideOf(session.PlayAreaOf(battle.Player)) == BoardSide.Opponent;
            presentation.Present(async () =>
            {
                Clear();
                await ShowPowers(powers.Where(power => power.Circle.IsSame(attacker)), attackerIsOpponents);
                await ShowPowers(powers.Where(power => targets.ContainsSame(power.Circle)), !attackerIsOpponents);
            });

            Task ShowPowers(IEnumerable<(UnitCircle Circle, int Power)> units, bool opponents)
                => Task.WhenAll(units.ToList().Select(unit => Add(unit.Circle, (Control)driver.ViewOf(unit.Circle), opponents).Enter(unit.Power, animate)));
        }
    }

    // The attacker first
    private static List<(UnitCircle Circle, int Power)> PowersOf(VanguardBattle? battle) => battle is null ? [] :
        new[] { battle.AttackerSpace }.Concat(battle.TargetSpaces)
            .Where(circle => !circle.IsEmpty)
            .Select(circle => (circle, circle.GetOverallPower()))
            .ToList();

    /// <summary>The badge on <paramref name="circle"/>'s unit; null while it isn't in the battle shown.</summary>
    public PowerBadge? BadgeOf(UnitCircle circle) => badges.GetValueOrDefault(circle);

    /// <summary>A badge over <paramref name="view"/>, the zone view of <paramref name="circle"/>.</summary>
    private PowerBadge Add(UnitCircle circle, Control view, bool opponents)
    {
        var badge = BadgeScene.Instantiate<PowerBadge>();
        badge.Opponent = opponents;
        badge.Hide();
        AddChild(badge);
        // As seen on screen: the opponent's zones are turned around
        var toLocal = GetGlobalTransform().AffineInverse() * view.GetGlobalTransform();
        var room = toLocal * new Rect2(Vector2.Zero, view.Size);
        badge.Position = room.Position + room.Size * Place - badge.Size / 2;
        badges[circle] = badge;
        return badge;
    }

    private void Clear()
    {
        foreach(var badge in badges.Values) badge.QueueFree();
        badges.Clear();
    }

    private void Unbind()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }

    public override void _ExitTree() => Unbind();
}
