using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Skills;
using ArC.CardGames.YuGiOh;

/// <summary>A link of the chain on the board: the card activated, and its number.</summary>
public readonly record struct ShownChainLink(CardBase Card, int Number);

/// <summary>
/// The chain as the board shows it so far, which is behind the game: a link is in it from just before its card's activation
/// plays until the link resolved. Create it before what plays the activations (<see cref="YuGiOhActivations"/>), so the
/// number is there while the card is held up.
/// </summary>
public sealed class YuGiOhChainLinks : IDisposable
{
    readonly List<(SkillRun Run, ShownChainLink Link)> shown = [];
    readonly List<IDisposable> subscriptions = [];

    public YuGiOhChainLinks(YuGiOhGameSession session, ArcDriver driver)
    {
        var context = driver.ContextFor(BoardSide.Both);
        var events = session.EventBus;
        subscriptions.Add(events.Subscribe<SkillUseStartedEvent>(started =>
        {
            // It only joins the chain once its costs are paid, as the next link
            if(started.Run.Chain is { } chain) context.Present(Shows(started.Run, chain.Links.Count + 1));
            return Task.CompletedTask;
        }));
        subscriptions.Add(events.Subscribe<ChainLinkAddedEvent>(added =>
        {
            context.Present(Shows(added.Link.Run, added.Link.Number));
            return Task.CompletedTask;
        }));
        subscriptions.Add(events.Subscribe<ChainLinkResolvedEvent>(resolved =>
        {
            context.Present(() => Remove(resolved.Link.Run));
            return Task.CompletedTask;
        }));
    }

    /// <summary>The links shown now, in the order they were activated.</summary>
    public IReadOnlyList<ShownChainLink> Shown => shown.Select(entry => entry.Link).ToList();

    private Action Shows(SkillRun run, int number) => () =>
    {
        Remove(run);
        shown.Add((run, new(run.Activation.Card, number)));
    };

    private void Remove(SkillRun run) => shown.RemoveAll(entry => entry.Run.IsSame(run));

    public void Dispose()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }
}
