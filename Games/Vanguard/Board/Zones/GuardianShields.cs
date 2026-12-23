using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Stats;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Shows each guardian's shield (VanguardStats.Shield: printed, plus effects, e.g. +5000 from an interceptor's skill) instead of its power,
/// under the guardian circle's ZoneView (bound to its GuardZone like any zone extension). Reads the shields each time
/// the game settles (effects have no event of their own) and shows them in step with the board.
/// </summary>
public partial class GuardianShields : Node, IBindable<GuardZone>
{
    IDisposable? reading;
    readonly Dictionary<CardBase, int> shields = new(ReferenceEqualityComparer.Instance);

    public void Bind(GuardZone guardZone)
    {
        reading?.Dispose();
        var zone = GetParent() as ZoneView ?? throw new InvalidOperationException($"{GetPath()}: {nameof(GuardianShields)} goes directly under the guardian circle's zone");
        reading = SettledReading.Of(this.DependOn<VanguardGameSession>().EventBus, this.DependOn<PresentationContext>(),
            () => guardZone.CardsInPlay.Select(guardian => (guardian.Card, Shield: StatService.ValueOf(guardian, VanguardStats.Shield))).ToList(),
            read =>
            {
                shields.Clear();
                foreach(var (card, shield) in read) shields[card] = shield;
                zone.Refresh();
            });

        // Every card shown here is a guardian: its shield as last read (printed until then)
        zone.Decorate(node =>
        {
            if(node is not VanguardCardComponent guardian || guardian.CurrentCard is not VanguardCard card) return;
            guardian.GuardMode = true;
            guardian.Guard = shields.TryGetValue(card, out var shield) ? shield : card.Guard;
        });
    }

    public override void _ExitTree() => reading?.Dispose();
}
