using ArC.CardGames.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Draws each Vanguard battle on the board: a line from the attacker to each of its targets (marked with their arrows), and from
/// the booster to the unit it boosts, until the battle ends. Both players' attacks, so a bot's are easy to follow.
/// Bound to the session (ArcDriver.BindAll); finds the circles' views through the ArcDriver an ancestor provides, and
/// draws in step with the board.
/// </summary>
public partial class VanguardBattleLines : ZoneLinesLayer, IBindable<VanguardGameSession>
{
    [Export] public float AttackSpeed { get; set; } = 1.6f;
    [Export] public float AttackTextureScale { get; set; } = 0.4f;
    [Export] public float BoostSpeed { get; set; } = 1.6f;
    [Export] public float BoostTextureScale { get; set; } = 0.4f;

    readonly List<IDisposable> subscriptions = [];

    public void Bind(VanguardGameSession session)
    {
        Unbind();
        var presentation = this.DependOn<PresentationContext>();
        var driver = this.DependOn<ArcDriver>();
        IZoneView ViewOf(UnitCircle circle) => driver.ViewOf(circle);

        // The declared attack, boosted or not; published inside its battle, which holds the circles
        subscriptions.Add(session.EventBus.Subscribe<AttackRequest>(_ =>
        {
            if(session.Actions.Current<VanguardBattle>() is not { } battle) return;
            var from = ViewOf(battle.AttackerSpace);
            var targets = battle.TargetSpaces.Select(ViewOf).ToList();
            var booster = battle.Booster is { } boosting ? ViewOf(boosting) : null;
            presentation.Present(() => DrawBattle(from, targets, booster, presentation));
        }));
        // A battle is published once it's over
        subscriptions.Add(session.EventBus.Subscribe<VanguardBattle>(_ => presentation.Present(Clear)));
    }

    /// <summary>Draws an attack from <paramref name="from"/> on each of <paramref name="targets"/>, with its sound and its boost if any, until <see cref="ZoneLinesLayer.Clear"/>.</summary>
    public void DrawBattle(IZoneView from, IReadOnlyList<IZoneView> targets, IZoneView? booster, PresentationContext presentation)
    {
        if(booster is not null) Draw((Control)booster, (Control)from, BoostSpeed, BoostTextureScale);
        presentation.PlaySfx(VanguardSfx.Target);
        foreach(var to in targets)
        {
            Draw((Control)from, (Control)to, AttackSpeed, AttackTextureScale);
            Target(to);
        }
    }

    private void Unbind()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }

    public override void _ExitTree() => Unbind();
}
