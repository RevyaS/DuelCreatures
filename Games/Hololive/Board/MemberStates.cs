using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Hololive;
using ArC.CardGames.Stats;

/// <summary>
/// Keeps every member card on the board showing its state in play (<see cref="MemberState"/>): the cheers attached to it
/// and the HP it has left. Neither has a view of its own and damage comes with no move, so the states are read after
/// each move (a cheer attached or archived, a member moving, blooming or leaving) and each time the game settles, and
/// given to the member cards in order with the board's animations.
/// </summary>
public sealed class MemberStates : IDisposable
{
    readonly HololiveGameSession session;
    readonly ArcDriver driver;
    readonly IDisposable moves;

    public MemberStates(HololiveGameSession session, ArcDriver driver)
    {
        this.session = session;
        this.driver = driver;
        moves = session.EventBus.Subscribe<CardsMoved>(_ => Read());
        session.EventBus.Settled += OnSettled;
    }

    private Task OnSettled()
    {
        Read();
        return Task.CompletedTask;
    }

    // Read now: the game runs ahead of what is shown
    private void Read()
    {
        var board = session.Game.Board;
        var states = new[] { board.Player1Area, board.Player2Area }
            .SelectMany(area => area.MembersInPlay)
            .Select(member => (member.Card, State: new MemberState(
                member.Attached(HololiveAttachments.Cheers).Cards,
                StatService.ValueOf(member, HololiveStats.Hp) - StatService.ValueOf(member, HololiveStats.Damage), 
                StatService.ValueOf(member, HololiveStats.Hp))))
            .ToList();
        driver.ContextFor(BoardSide.Both).Present(() => Show(states));
    }

    private void Show(List<(CardBase Card, MemberState State)> states)
    {
        foreach(var (card, state) in states)
        {
            foreach(var view in driver.Views)
            {
                if(view.FindCardNode(card) is HololiveCardComponent node) node.ShowInPlay(state);
            }
        }
    }

    public void Dispose()
    {
        moves.Dispose();
        session.EventBus.Settled -= OnSettled;
    }
}
