using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Vanguard's battle lines (see BattleLines): the powers first (%BattlePowers), then an attack flies at each of its targets once (<see cref="VolleyScene"/>, an
/// AttackVolley) instead of staying drawn, as BattlePowers marks who fights whom; a boosted one also has a line from the
/// booster to the unit it boosts meanwhile.
/// </summary>
public partial class VanguardBattleLines : BattleLines
{
    [Export] public PackedScene VolleyScene { get; set; } = null!;

    BattlePowers Powers => GetNode<BattlePowers>($"%Battle{nameof(Powers)}");

    protected override Func<Task> ReadIntro(Battle battle) => battle is VanguardBattle fought ? Powers.Read(fought) : base.ReadIntro(battle);

    protected override void ClearAttack()
    {
        base.ClearAttack();
        Powers.Clear();
    }

    protected override IEnumerable<ICardSpace> SupportersOf(Battle battle) => battle is VanguardBattle { Booster: { } booster } ? [ booster ] : [];

    protected override async Task Aim(ShownAttack attack)
    {
        // Its side has no animations
        if(attack.Flights is null)
        {
            ClearLines();
            return;
        }
        if(VolleyScene is null) throw new InvalidOperationException($"{Name}: set {nameof(VolleyScene)} (AttackVolley.tscn)");
        await Task.WhenAll(attack.Targets.Select(async target =>
        {
            var volley = VolleyScene.Instantiate<AttackVolley>();
            AddChild(volley);
            await volley.Fly(CentreOf((Control)attack.From), CentreOf((Control)target));
            if(IsInstanceValid(volley)) volley.QueueFree();
        }));
        // The booster's, which would run over the attacker's power
        ClearLines();
    }
}
