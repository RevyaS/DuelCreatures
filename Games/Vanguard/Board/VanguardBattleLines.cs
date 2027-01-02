using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Vanguard's battle lines (see BattleLines): as the powers show (%BattlePowers), an attack flies at each of its targets once
/// (<see cref="VolleyScene"/>, an AttackVolley) instead of staying drawn, as BattlePowers marks who fights whom; a boosted one
/// also has an arrow from the booster to the unit it boosts meanwhile (<see cref="BoostScene"/>, a BoostArrow). While the player is
/// asked to guard, the guard screen has it fly over and over (<see cref="StartLoop"/>).
/// </summary>
public partial class VanguardBattleLines : BattleLines
{
    [Export] public PackedScene VolleyScene { get; set; } = null!;
    [Export] public PackedScene BoostScene { get; set; } = null!;

    readonly List<BoostArrow> boosts = [];
    (AttackVolley Volley, IZoneView From, IZoneView Target)? looping;

    BattlePowers Powers => GetNode<BattlePowers>($"%Battle{nameof(Powers)}");

    protected override Func<Task> ReadAlongside(Battle battle) => battle is VanguardBattle fought ? Powers.Read(fought) : base.ReadAlongside(battle);

    protected override void ClearAttack()
    {
        base.ClearAttack();
        ClearBoosts();
        StopLoop();
        Powers.Clear();
        GetNode<PerfectGuards>($"%{nameof(PerfectGuards)}").Clear();
    }

    protected override IEnumerable<ICardSpace> SupportersOf(Battle battle) => battle is VanguardBattle { Booster: { } booster } ? [ booster ] : [];

    protected override void Support(ShownAttack attack)
    {
        // Its side has no animations
        if(attack.Flights is null) return;
        if(BoostScene is null) throw new InvalidOperationException($"{Name}: set {nameof(BoostScene)} (BoostArrow.tscn)");
        foreach(var supporter in attack.Supporters)
        {
            var boost = BoostScene.Instantiate<BoostArrow>();
            AddChild(boost);
            boosts.Add(boost);
            boost.Loop(CentreOf((Control)supporter), CentreOf((Control)attack.From));
        }
    }

    private void ClearBoosts()
    {
        foreach(var boost in boosts) boost.QueueFree();
        boosts.Clear();
    }

    protected override async Task Aim(ShownAttack attack)
    {
        // Its side has no animations
        if(attack.Flights is null) return;
        await Task.WhenAll(attack.Targets.Select(async target =>
        {
            var volley = AddVolley();
            await volley.Fly(CentreOf((Control)attack.From), CentreOf((Control)target));
            if(IsInstanceValid(volley)) volley.QueueFree();
        }));
        // It would run over the attacker's power
        ClearBoosts();
    }

    /// <summary>Shows the attack from <paramref name="from"/> at <paramref name="target"/> over and over, until <see cref="StopLoop"/> or the battle ends.</summary>
    public void StartLoop(IZoneView from, IZoneView target)
    {
        StopLoop();
        var volley = AddVolley();
        looping = (volley, from, target);
        volley.Loop(CentreOf((Control)from), CentreOf((Control)target)).ReportErrors();
    }

    public void StopLoop()
    {
        looping?.Volley.QueueFree();
        looping = null;
    }

    /// <summary>Flies between the circles where they are now, after the board's circles moved.</summary>
    public void FollowCircles()
    {
        if(looping is { } now) StartLoop(now.From, now.Target);
    }

    private AttackVolley AddVolley()
    {
        if(VolleyScene is null) throw new InvalidOperationException($"{Name}: set {nameof(VolleyScene)} (AttackVolley.tscn)");
        var volley = VolleyScene.Instantiate<AttackVolley>();
        AddChild(volley);
        return volley;
    }
}
