using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// Shows each cheer going to the member it's attached to, wherever it comes from (the cheer deck, life, the archive, another
/// member), in step with the board. The cheers of a member have no view of their own, so the board doesn't animate
/// them by itself. How it looks: <see cref="HololiveEffects.AttachCheer"/>.
/// </summary>
public sealed class CheerAttachments : IDisposable
{
    readonly ArcDriver driver;
    readonly HololiveEffects effects;
    readonly Presenter presenter;
    readonly IDisposable moves;

    /// <summary>Create it once <paramref name="driver"/> started, so a cheer has left its zone before it flies, and before what shows the cheers' counts.</summary>
    public CheerAttachments(EventBus eventBus, ArcDriver driver, HololivePresentation look)
    {
        this.driver = driver;
        presenter = driver.ContextFor(BoardSide.Both).Presenter;
        effects = new(look, presenter);
        moves = eventBus.Subscribe<CardsMovedEvent>(OnMoved);
    }

    private void OnMoved(CardsMovedEvent moved)
    {
        if(moved.To is not AttachedCards to || !HololiveAttachments.Cheers.Matches(to)) return;
        // As of now: the game runs ahead, and a bloom changes the holder's card
        var member = to.Holder.Card;
        var giver = (moved.From as AttachedCards)?.Holder.Card;
        var context = driver.ContextFor(driver.SideOf(moved.PlayArea));
        foreach(var cheer in moved.Cards) context.Present(() => Attach(cheer, giver, member, context));
    }

    private Task Attach(CardBase cheer, CardBase? giver, CardBase member, PresentationContext context)
    {
        // From another member, it leaves from that one's card
        var from = giver is null ? presenter.Sightings.LastTransform(cheer) : ViewShowing(giver)?.FindCardNode(giver)?.GetGlobalTransform();
        if(from is not { } start || ViewShowing(member) is not { } view) return Task.CompletedTask;
        return effects.AttachCheer(cheer, start, member, view, context);
    }

    private IZoneView? ViewShowing(CardBase card) => driver.Views.FirstOrDefault(view => view.FindCardNode(card) is not null);

    public void Dispose() => moves.Dispose();
}
