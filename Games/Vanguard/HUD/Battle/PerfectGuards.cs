using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// The perfect guards of the battle being fought: once one's skill is paid for and resolves, its cut-in plays (%CutIn, a
/// SentinelCutIn) with its sound, then the unit it protects has a <see cref="ShieldScene"/> over its box until the battle lines say the battle is
/// over (<see cref="Clear"/>). Over the board but under its battle powers, full size; only the cut-in is above everything (its ZIndex).
/// </summary>
public partial class PerfectGuards : Control, IBindable<VanguardGameSession>
{
    /// <summary>What marks a protected unit: any Control, sized to the unit's box.</summary>
    [Export] public PackedScene ShieldScene { get; set; } = null!;

    // By the box each is over
    readonly Dictionary<Control, Control> shields = [];
    IDisposable? subscription;

    public void Bind(VanguardGameSession session)
    {
        subscription?.Dispose();
        var driver = this.DependOn<ArcDriver>();
        subscription = session.EventBus.Subscribe<NullifyAttackRequest>(nullified =>
        {
            var box = (Control)driver.ViewOf(nullified.Target);
            var side = driver.SideOf(session.PlayAreaOf(nullified.Player));
            var context = driver.ContextFor(side);
            context.Present(() => Protect(box, side == BoardSide.Opponent, Presenter.Animates(side), context));
        });
    }

    /// <summary>Plays the cut-in of a perfect guard, the opponent's or the player's, then marks <paramref name="box"/>, the protected unit's.</summary>
    public async Task Protect(Control box, bool opponents, bool animate, PresentationContext context)
    {
        if(ShieldScene is null) throw new InvalidOperationException($"{GetPath()}: set {nameof(ShieldScene)} (PerfectGuardShield.tscn)");
        context.PlaySfx(VanguardSfx.Sentinel);
        if(animate) await GetNode<SentinelCutIn>("%CutIn").Play(opponents);
        if(shields.ContainsKey(box)) return;
        var shield = ShieldScene.Instantiate<Control>();
        AddChild(shield);
        shields[box] = shield;
        Place(shield, box);
    }

    /// <summary>The mark over <paramref name="box"/>; null while it isn't protected.</summary>
    public Control? ShieldOn(Control box) => shields.GetValueOrDefault(box);

    /// <summary>No unit is protected any more.</summary>
    public void Clear()
    {
        foreach(var shield in shields.Values) shield.QueueFree();
        shields.Clear();
    }

    /// <summary>Puts the marks back on their units, after the board's circles moved.</summary>
    public void FollowCircles()
    {
        foreach(var (box, shield) in shields) Place(shield, box);
    }

    // As seen on screen: the opponent's zones are turned around
    private void Place(Control shield, Control box)
    {
        var seen = GetGlobalTransform().AffineInverse() * box.GetGlobalTransform() * new Rect2(Vector2.Zero, box.Size);
        shield.Position = seen.Position;
        shield.Size = seen.Size;
    }

    public override void _ExitTree() => subscription?.Dispose();
}
