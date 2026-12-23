using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// Draws each Hololive performance on the board: a line from the performing member's position to the member it hits
/// (marked), held <see cref="AttackHold"/> seconds so it can be followed (a bot's too), until the art dealt its damage.
/// Bound to the session (ArcDriver.BindAll); finds the positions' views through the ArcDriver an ancestor provides, and
/// draws in step with the board.
/// </summary>
public partial class HololiveBattleLines : ZoneLinesLayer, IBindable<HololiveGameSession>
{
    [Export] public float Speed { get; set; } = 1.6f;
    [Export] public float TextureScale { get; set; } = 0.4f;
    /// <summary>Seconds the board waits once an attack is drawn, so it can be seen before the damage.</summary>
    [Export] public float AttackHold { get; set; } = 0.3f;

    readonly List<IDisposable> subscriptions = [];

    public void Bind(HololiveGameSession session)
    {
        Unbind();
        var presentation = this.DependOn<PresentationContext>();
        var driver = this.DependOn<ArcDriver>();
        var areas = session.Game.Board.PlayAreas;

        // The position holding a member, on either side
        ICardSpace SpaceOf(CardInPlay member)
            => areas.Select(area => (ICardSpace?)area.FieldSpaceOf<IFieldSpace>(member)).FirstOrDefault(space => space is not null)
                ?? throw new InvalidOperationException($"{member.Card.Name} is on neither stage");

        subscriptions.Add(session.EventBus.Subscribe<PerformArtDeclarationEvent>(declared =>
        {
            var (from, to) = (driver.ViewOf(SpaceOf(declared.From)), driver.ViewOf(SpaceOf(declared.To)));
            presentation.Present(() => PlayAttack(from, to));
        }));
        subscriptions.Add(session.EventBus.Subscribe<ArtPerformedEvent>(_ => presentation.Present(Clear)));
    }

    /// <summary>Draws a performance from <paramref name="from"/> on <paramref name="to"/> instead of the last one; the line stays until <see cref="ZoneLinesLayer.Clear"/>.</summary>
    public async Task PlayAttack(IZoneView from, IZoneView to)
    {
        Clear();
        Draw((Control)from, (Control)to, Speed, TextureScale);
        Target(to);
        await ToSignal(GetTree().CreateTimer(AttackHold), SceneTreeTimer.SignalName.Timeout);
    }

    private void Unbind()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }

    public override void _ExitTree() => Unbind();
}
