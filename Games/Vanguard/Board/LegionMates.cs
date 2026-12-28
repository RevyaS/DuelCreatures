using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Vanguard;

/// <summary>
/// Shows each vanguard in Legion together with its mate, in one box (<see cref="VanguardCardComponent.Mate"/>). The mate is attached to the
/// vanguard and has no view of its own, so it's read after each move and each time the game settles; as the vanguard
/// Legions, its mate flies there first.
/// </summary>
public sealed class LegionMates : IDisposable
{
    readonly VanguardGameSession session;
    readonly ArcDriver driver;
    readonly SettledReading reading;
    readonly IDisposable moves;

    public LegionMates(VanguardGameSession session, ArcDriver driver)
    {
        this.session = session;
        this.driver = driver;
        reading = SettledReading.Of(session.EventBus, driver.ContextFor(BoardSide.Both), Read, Show);
        moves = session.EventBus.Subscribe<CardsMovedEvent>(moved =>
        {
            if(moved.Reason is LegionRequest legion && VanguardAttachments.Mate.Matches(moved.To)) PresentArrival(legion, moved);
            reading.Read();
        });
    }

    /// <summary>The mate <paramref name="unit"/> is in Legion with now; not one kept under a G unit.</summary>
    public static VanguardCard? MateOf(CardInPlay? unit)
        => unit is null or { Card: VanguardGZoneCard } ? null : unit.Attached(VanguardAttachments.Mate).Cards.SingleOrDefault();

    /// <summary>Shows <paramref name="mate"/> with <paramref name="leader"/>, where <paramref name="view"/> shows it; null for none.</summary>
    public static void Show(ICardLocation view, CardBase leader, VanguardCard? mate)
    {
        if(view.FindCardNode(leader) is VanguardCardComponent node) node.Mate = mate;
    }

    private void PresentArrival(LegionRequest legion, CardsMovedEvent moved)
    {
        var circle = session.PlayAreaOf(legion.Player) is VanguardPlayArea area ? area.Vanguard : throw new InvalidOperationException($"{legion.Player} has no Vanguard play area");
        var view = driver.ViewOf(circle);
        var context = driver.ContextFor(driver.SideOf(area));
        context.PresentArrival(legion.Mate, VanguardMoves.Legion, view, driver.Shows(moved.From) ? driver.ViewOf(moved.From) : null, () => {}, faceUp: true);
        context.Present(() =>
        {
            Show(view, legion.Leader, legion.Mate);
            context.PlaySfx(VanguardSfx.Legion);
        });
    }

    private List<(IZoneView View, CardBase Card, VanguardCard? Mate)> Read()
    {
        var board = session.Game.Board;
        return new[] { board.Player1Area, board.Player2Area }
            .Where(area => area.Vanguard.InPlay is not null)
            .Select(area => (driver.ViewOf(area.Vanguard), area.Vanguard.InPlay!.Card, MateOf(area.Vanguard.InPlay)))
            .ToList();
    }

    private static void Show(List<(IZoneView View, CardBase Card, VanguardCard? Mate)> vanguards)
    {
        foreach(var (view, card, mate) in vanguards) Show(view, card, mate);
    }

    public void Dispose()
    {
        moves.Dispose();
        reading.Dispose();
    }
}
