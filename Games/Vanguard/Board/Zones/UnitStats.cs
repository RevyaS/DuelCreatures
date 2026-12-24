using System;
using System.Threading.Tasks;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Shows a unit's power and critical with every effect on it, under a unit circle zone (bound to its UnitCircle like
/// any zone extension). Effects change without an event of their own (e.g. "+4000 while your hand has 4+ cards"), so
/// it reads them each time the game settles and shows them in step with the board, counting to the new values.
/// </summary>
public partial class UnitStats : Node, IBindable<UnitCircle>
{
    // The unit on the circle and its numbers; none on an empty circle
    private sealed record Reading(VanguardCard Card, int Power, int Critical);

    CardArea zone = null!;
    PresentationContext? presentation;
    IDisposable? reading;

    public void Bind(UnitCircle circle)
    {
        reading?.Dispose();
        zone = GetParent() as CardArea ?? throw new InvalidOperationException($"{GetPath()}: {nameof(UnitStats)} goes directly under a unit circle zone");
        presentation = this.DependOn<PresentationContext>();
        reading = SettledReading.Of(this.DependOn<VanguardGameSession>().EventBus, presentation,
            () => circle.Card is { } card ? new Reading(card, circle.GetOverallPower(), circle.GetOverallCritical()) : null,
            read => read is null ? Task.CompletedTask : Show(read.Card, read.Power, read.Critical));
    }

    private Task Show(VanguardCard card, int power, int critical)
        => zone.FindCardNode(card) is VanguardCardComponent node ? Show(node, power, critical, presentation) : Task.CompletedTask;

    /// <summary>Counts <paramref name="node"/>'s power and critical to these while their panel pulses; at once when its side doesn't animate.</summary>
    public static async Task Show(VanguardCardComponent node, int power, int critical, PresentationContext? presentation)
    {
        var oldPower = node.Power;
        var oldCritical = node.Critical;
        if(oldPower == power && oldCritical == critical) return;

        if(presentation?.Presenter.Flights is { } flights && Presenter.Animates(presentation.Side))
        {
            var panel = node.StatsPanel;
            panel.PivotOffset = panel.Size / 2;
            await Task.WhenAll(
                flights.PlayKeyframes(panel, PresentationConfig.StatChangePulse),
                flights.Animate(PresentationConfig.StatChange, weight =>
                {
                    if(!IsInstanceValid(node)) return;
                    node.Power = Mathf.RoundToInt(Mathf.Lerp(oldPower, power, weight));
                    node.Critical = Mathf.RoundToInt(Mathf.Lerp(oldCritical, critical, weight));
                }));
        }
        if(IsInstanceValid(node))
        {
            node.Power = power;
            node.Critical = critical;
        }
    }

    public override void _ExitTree() => reading?.Dispose();
}
