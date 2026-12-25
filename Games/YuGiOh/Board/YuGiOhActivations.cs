using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Skills;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// Plays YuGiOh's activations and Xyz Summons on the board as the game raises them, in step with it (how they look:
/// <see cref="YuGiOhEffects"/>):
/// <list type="bullet">
/// <item>A card activated where it is (a trap just turned face up, a spell, a monster's effect): it rises with the
/// activation sound, and goes back down.</item>
/// <item>A card activated from the hand: it comes out of the hand to the middle of its player's field, turning face up if it
/// was hidden, rises, and stays up until it goes where the game sends it (e.g. the Graveyard, as a cost).</item>
/// <item>A spell played from the hand (<see cref="YuGiOhMoves.PlayFromHand"/>): it turns face up on its way over its zone,
/// rises there and goes down onto it; it isn't activated again in place.</item>
/// <item>An Xyz Summon (<see cref="YuGiOhMoves.XyzSummon"/>): the materials stay shown where they were while the monster rises
/// above its zone, then they rise to it and go under it, and it lands with them on its zone.</item>
/// <item>A negated activation or effect (<see cref="ActivationNegatedEvent"/>, <see cref="SkillNegatedEvent"/>): the card greys out
/// a moment where it is, with the negation sound.</item>
/// </list>
/// </summary>
public sealed class YuGiOhActivations : IDisposable
{
    readonly YuGiOhGameSession session;
    readonly ArcDriver driver;
    readonly YuGiOhEffects effects;
    readonly Presenter presenter;
    readonly List<IDisposable> subscriptions = [];

    // Spells whose activation their flight from the hand already showed
    readonly HashSet<CardBase> shownOnTheWay = new(ReferenceEqualityComparer.Instance);
    // Xyz materials that left their zones and haven't gone under their monster yet
    readonly List<CardBase> gathering = [];
    // Each Xyz Summon's materials, in the order the summons were made (their flights play in that order)
    readonly Queue<IReadOnlyList<CardBase>> summonMaterials = new();

    public YuGiOhActivations(YuGiOhGameSession session, ArcDriver driver, YuGiOhPresentation look)
    {
        this.session = session;
        this.driver = driver;
        presenter = driver.ContextFor(BoardSide.Both).Presenter;
        effects = new(look, presenter);
        presenter.UsePath(YuGiOhMoves.PlayFromHand, flight =>
        {
            shownOnTheWay.Add(flight.Card);
            return effects.PlayFromHand(flight);
        });
        presenter.UsePath(YuGiOhMoves.XyzSummon, flight => effects.XyzSummon(flight, summonMaterials.TryDequeue(out var materials) ? materials : []));

        var events = session.EventBus;
        subscriptions.Add(events.Subscribe<SkillUseStartedEvent>(started =>
        {
            OnActivated(started.Run);
            return Task.CompletedTask;
        }));
        // Activated from the hand: once its costs are paid the card is wherever they sent it; if it's still in the hand, it goes back
        subscriptions.Add(events.Subscribe<ChainLinkAddedEvent>(added =>
        {
            LetGo(added.Link.Run);
            return Task.CompletedTask;
        }));
        subscriptions.Add(events.Subscribe<SkillUseEndedEvent>(ended =>
        {
            LetGo(ended.Run);
            return Task.CompletedTask;
        }));
        subscriptions.Add(events.Subscribe<ActivationNegatedEvent>(negated =>
        {
            OnNegated(negated.Link.Run);
            return Task.CompletedTask;
        }));
        subscriptions.Add(events.Subscribe<SkillNegatedEvent>(negated =>
        {
            OnNegated(negated.Run);
            return Task.CompletedTask;
        }));
        // Nothing shown above the board outlives a settled game with no summon going on: whatever wasn't gathered or let go is taken away (and named)
        events.Settled += OnSettled;
        subscriptions.Add(new Disposable(() => events.Settled -= OnSettled));
        subscriptions.Add(events.Subscribe<CardsMovedEvent>(moved =>
        {
            OnMoved(moved);
            return Task.CompletedTask;
        }));
    }

    #region Activations
    private void OnActivated(SkillRun run)
    {
        var (card, from) = (run.Activation.Card, run.Activation.From);
        if(!driver.Shows(from)) return;
        var area = session.PlayAreaOf(run.Player);
        var context = driver.ContextFor(driver.SideOf(area));
        var view = driver.ViewOf(from);
        if(from is Hand) context.Present(() => effects.RevealFromHand(card, view, RevealSpot(area), context));
        else context.Present(() => shownOnTheWay.Remove(card) ? Task.CompletedTask : effects.Rise(card, view, context));
    }

    // The card held up from the hand goes back to it, unless it already went somewhere (its arrival took it down)
    private void LetGo(SkillRun run)
    {
        var card = run.Activation.Card;
        driver.ContextFor(BoardSide.Both).Present(() => presenter.Sightings.Unpark(card));
    }

    // Greys the card out where it's shown now (wherever its activation sent it), then back
    private void OnNegated(SkillRun run)
    {
        var card = run.Activation.Card;
        var context = driver.ContextFor(driver.SideOf(session.PlayAreaOf(run.Player)));
        context.Present(() => effects.Negate(driver.Views.Select(view => view.FindCardNode(card)).FirstOrDefault(found => found is not null), context));
    }

    // The middle of the player's field, where a card activated from the hand is shown
    private Vector2 RevealSpot(PlayAreaBase area) => CenterOf(driver.AreaViews.TryGetValue(area, out var view) ? view : presenter.Flights!);
    #endregion

    #region Xyz Summons
    private void OnMoved(CardsMovedEvent moved)
    {
        // A material leaving its zone for the summon's transit: still shown there until the monster gathers it
        if(moved.To is Transit && driver.Shows(moved.From))
        {
            var view = driver.ViewOf(moved.From);
            var context = driver.ContextFor(driver.SideOf(moved.PlayArea));
            foreach(var material in moved.Cards)
            {
                gathering.Add(material);
                context.Present(() => effects.KeepShowing(material, view, context));
            }
        }
        // Materials that go elsewhere instead (the summon was negated): their move is shown like any other
        if(moved.From is Transit && driver.Shows(moved.To))
        {
            foreach(var material in moved.Cards)
            {
                gathering.RemoveAll(card => card.IsSame(material));
                driver.ContextFor(BoardSide.Both).Present(() => effects.DropMaterial(material));
            }
        }
        // The monster itself arriving (every move of the summon has its reason, the materials' too)
        if(moved.Reason is PlayUnitRequest { Mechanic: XyzSummonMechanic } summon && moved.Cards.Any(card => card.IsSame(summon.Card)))
        {
            // In step with the board, just before the monster's flight: an earlier settling still to be shown empties the queue
            var materials = gathering.ToList();
            driver.ContextFor(BoardSide.Both).Present(() => summonMaterials.Enqueue(materials));
            gathering.Clear();
        }
    }

    #endregion

    private Task OnSettled()
    {
        // The game also settles in the middle of a summon: its materials are still on their way to the monster
        if(session.Actions.OpenTransits.Count > 0) return Task.CompletedTask;
        driver.ContextFor(BoardSide.Both).Present(() =>
        {
            foreach(var material in effects.DropMaterials())
            {
                GD.PushWarning($"{nameof(YuGiOhActivations)}: {material.Name} was still shown as an Xyz material once the game settled");
            }
            summonMaterials.Clear();
            foreach(var card in presenter.Sightings.UnparkAll())
            {
                GD.PushWarning($"{nameof(YuGiOhActivations)}: {card.Name} was still held up after its activation once the game settled");
            }
        });
        return Task.CompletedTask;
    }

    // The control's centre on screen, rotated or not (the far side's play area is turned half a turn)
    public static Vector2 CenterOf(Control control) => control.GetGlobalTransform() * (control.Size / 2);

    public void Dispose()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
        effects.DropMaterials();
    }
}
