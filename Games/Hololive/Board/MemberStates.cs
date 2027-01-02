using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Hololive;
using ArC.CardGames.Stats;

/// <summary>
/// Keeps every member card on the board showing its state in play (<see cref="MemberState"/>): the cheers attached to it,
/// its HP, the damage on it and its Arts+. None has a view of its own and damage and Arts+ come with no move, so the states are read after
/// each move (a cheer attached or archived, a member moving, blooming or leaving) and each time the game settles, and
/// given to the member cards in order with the board's animations.
/// </summary>
public sealed class MemberStates : IDisposable
{
    readonly HololiveGameSession session;
    readonly ArcDriver driver;
    readonly SettledReading reading;
    readonly IDisposable moves;

    public MemberStates(HololiveGameSession session, ArcDriver driver)
    {
        this.session = session;
        this.driver = driver;
        reading = SettledReading.Of(session.EventBus, driver.ContextFor(BoardSide.Both), ReadStates, Show);
        moves = session.EventBus.Subscribe<CardsMovedEvent>(_ => reading.Read());
    }

    private List<(CardBase Card, MemberState State)> ReadStates()
    {
        var board = session.Game.Board;
        return new[] { board.Player1Area, board.Player2Area }
            .SelectMany(area => area.MembersInPlay)
            .Select(member => (member.Card, State: new MemberState(
                member.Attached(HololiveAttachments.Cheers).Cards,
                StatService.ValueOf(member, HololiveStats.Hp),
                StatService.ValueOf(member, HololiveStats.Damage),
                session.ArtsPlus(member))))
            .ToList<(CardBase Card, MemberState State)>();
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
        reading.Dispose();
    }
}
