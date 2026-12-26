using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using Godot;

/// <summary>One attack as the board shows it: a line from <paramref name="From"/> to each of <paramref name="Targets"/> (marked).</summary>
public sealed record ShownAttack(IZoneView From, IReadOnlyList<IZoneView> Targets)
{
    /// <summary>The zones lending the attacker their strength (a boost), each with a line to it.</summary>
    public IReadOnlyList<IZoneView> Supporters { get; init; } = [];
    /// <summary>The attacker and the cards attacked: in a row of several cards, the lines go between these instead of from the row's middle.</summary>
    public IReadOnlyList<CardBase> Cards { get; init; } = [];

    /// <summary>What a line to or from <paramref name="zone"/> meets: the attack's card in a row (while it's there), else the zone itself.</summary>
    public Control PlaceIn(IZoneView zone) => zone is ZoneView row && Cards.Select(row.FindCardNode).FirstOrDefault(node => node is not null) is { } card ? card : (Control)zone;

    /// <summary>Where the attacker's copy may move over the board; null when its side has no animations.</summary>
    public CardFlightLayer? Flights { get; init; }
}

/// <summary>
/// Draws every attack of any game on the board, both players', until its battle ends; an attack given other targets is
/// drawn anew. A direct attack points at the defender's hand. Bound to the session (ArcDriver.BindAll); finds the zones'
/// views through the ArcDriver an ancestor provides, and draws in step with the board. A game derives it only for what its
/// attacks have besides: what shows with it (<see cref="ReadAlongside"/>), who supports them (<see cref="SupportersOf"/>) and how that shows (<see cref="Support"/>), how they reach
/// their targets (<see cref="Aim"/>), how the attacker moves (<see cref="Strike"/>). It's the one component following a
/// battle from start to end: what else shows with it is shown by it, so the order is here and not in the scene.
/// </summary>
[GlobalClass]
public partial class BattleLines : ZoneLinesLayer, IBindable<GameSession>
{
    [Export] public float Speed { get; set; } = 1.6f;
    [Export] public float TextureScale { get; set; } = 0.4f;
    /// <summary>The lines from the supporters to the attacker.</summary>
    [Export] public float SupportSpeed { get; set; } = 1.6f;
    [Export] public float SupportTextureScale { get; set; } = 0.4f;
    /// <summary>Seconds the board waits once an attack is drawn, so it can be seen (a bot's too), before anything else happens or is asked.</summary>
    [Export] public float AttackHold { get; set; } = 0.5f;

    readonly List<IDisposable> subscriptions = [];

    public void Bind(GameSession session)
    {
        Unbind();
        var presentation = this.DependOn<PresentationContext>();
        var driver = this.DependOn<ArcDriver>();

        // Published inside its battle, which knows the defender
        subscriptions.Add(session.EventBus.Subscribe<AttackRequest>(attack =>
        {
            if(session.Actions.CurrentOf<Battle>() is { } battle) Show(battle, attack.Targets);
        }));
        subscriptions.Add(session.EventBus.Subscribe<ChangeAttackTargetsRequest>(change =>
        {
            presentation.Present(ClearAttack);
            Show(change.Battle, change.Battle.Targets);
        }));
        // A battle is published once it's over
        subscriptions.Add(session.EventBus.Subscribe<Battle>(_ => presentation.Present(ClearAttack)));

        // The zones are looked up now: by the time it's drawn, the game may be further
        void Show(Battle battle, IReadOnlyList<AttackTarget> targets)
        {
            if(ZonesOf(session, battle, targets) is not var (from, zones)) return;

            var attack = new ShownAttack(driver.ViewOf(from), zones.Select(driver.ViewOf).ToList())
            {
                Cards = [ battle.Attack.Attacker.Card, ..targets.OfType<AttackTarget.Unit>().Select(target => target.Card.Card) ],
                Supporters = SupportersOf(battle).Select(driver.ViewOf).ToList(),
                Flights = Presenter.Animates(driver.SideOf(session.PlayAreaOf(battle.Player))) ? presentation.Presenter.Flights : null,
            };
            var alongside = ReadAlongside(battle);
            presentation.Present(() => Task.WhenAll(alongside(), PlayAttack(attack)));
        }
    }

    /// <summary>
    /// The attacker's zone and those of <paramref name="targets"/> (the defender's hand for a direct attack); null when there
    /// is nothing to draw: the attack was stopped, or its cards left the field.
    /// </summary>
    public static (ICardSpace From, IReadOnlyList<ICardSpace> To)? ZonesOf(GameSession session, Battle battle, IReadOnlyList<AttackTarget> targets)
    {
        var defenders = session.PlayAreaOf(battle.Opponent);
        var zones = targets
            .Select(target => target is AttackTarget.Unit unit ? ZoneOf(defenders, unit.Card) : defenders.Hand)
            .OfType<ICardSpace>()
            .ToList();
        return zones.Count > 0 && ZoneOf(session.PlayAreaOf(battle.Player), battle.Attack.Attacker) is { } from ? (from, zones) : null;

        static ICardSpace? ZoneOf(PlayAreaBase area, CardInPlay card) => area.FieldSpaceOf<IFieldSpace>(card) as ICardSpace;
    }

    /// <summary>Draws <paramref name="attack"/>; its lines stay until <see cref="ZoneLinesLayer.Clear"/>.</summary>
    public async Task PlayAttack(ShownAttack attack)
    {
        Support(attack);
        // One card of a row isn't marked: that would mark the whole row
        foreach(var target in attack.Targets.Where(target => attack.PlaceIn(target) == target)) Target(target);
        await Aim(attack);
        await Strike(attack);
        if(AttackHold > 0) await this.Wait(AttackHold);
    }

    /// <summary>
    /// What shows together with the lines of <paramref name="battle"/>'s attack; nothing unless the game says. Read the game now
    /// and return how to show it: by then the game may be further.
    /// </summary>
    protected virtual Func<Task> ReadAlongside(Battle battle) => () => Task.CompletedTask;

    /// <summary>The battle is over, or its attack about to be drawn anew: nothing of it shows any more.</summary>
    protected virtual void ClearAttack() => Clear();

    /// <summary>The zones supporting <paramref name="battle"/>'s attacker; none unless the game says.</summary>
    protected virtual IEnumerable<ICardSpace> SupportersOf(Battle battle) => [];

    /// <summary>Shows the supporters lending the attacker their strength: a line from each, unless the game says otherwise.</summary>
    protected virtual void Support(ShownAttack attack)
    {
        foreach(var supporter in attack.Supporters) Draw((Control)supporter, (Control)attack.From, SupportSpeed, SupportTextureScale);
    }

    /// <summary>Shows the attack going from the attacker to its targets: a line to each that stays, unless the game says otherwise.</summary>
    protected virtual Task Aim(ShownAttack attack)
    {
        foreach(var target in attack.Targets) Draw(attack.PlaceIn(attack.From), attack.PlaceIn(target), Speed, TextureScale);
        return Task.CompletedTask;
    }

    /// <summary>What the attacker does once the lines are drawn (e.g. lunge at its target); nothing unless the game says.</summary>
    protected virtual Task Strike(ShownAttack attack) => Task.CompletedTask;

    private void Unbind()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }

    public override void _ExitTree() => Unbind();
}
