using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Hololive;

/// <summary>
/// Keeps every member card on the board showing the cheers attached to it. Attached cheers have no view of their own,
/// so after each move (a cheer attached or archived, a member moving, blooming or leaving) the counts as of that move
/// are given to the member cards, in order with the move's animation.
/// </summary>
public sealed class CheerCounts : IDisposable
{
    readonly IDisposable subscription;

    public CheerCounts(HololiveGameSession session, ArcDriver driver)
    {
        var board = session.Game.Board;
        subscription = session.EventBus.Subscribe<CardsMoved>(_ =>
        {
            var counts = new[] { board.Player1Area, board.Player2Area }
                .SelectMany(area => area.MembersInPlay)
                .Select(member => (member.Card, Cheers: member.Attached(HololiveAttachments.Cheers).Cards))
                .ToList();
            driver.ContextFor(BoardSide.Both).Present(() => Show(driver, counts));
        });
    }

    static void Show(ArcDriver driver, List<(CardBase Card, IReadOnlyList<CheerCard> Cheers)> counts)
    {
        foreach(var (card, cheers) in counts)
        {
            foreach(var view in driver.Views)
            {
                if(view.FindCardNode(card) is HololiveCardComponent node) node.ShowCheers(cheers);
            }
        }
    }

    public void Dispose() => subscription.Dispose();
}
