using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Vanguard;

/// <summary>
/// Shows the gift markers players get: Force and Protect II as badges on the circle they mark (<see cref="GiftBadges"/>), Accel as the
/// circle it adds (<see cref="AccelCircles"/>), bound to the game's as it's added. A Protect I is a card in the hand like any other.
/// </summary>
public sealed class ImaginaryGifts : IDisposable
{
    readonly ArcDriver driver;
    readonly IDisposable moves;

    public ImaginaryGifts(VanguardGameSession session, ArcDriver driver)
    {
        this.driver = driver;
        moves = session.EventBus.Subscribe<CardsMovedEvent>(moved =>
        {
            if(moved.To is not GiftZone || moved.PlayArea is not VanguardPlayArea area) return;
            var context = driver.ContextFor(driver.SideOf(area));
            context.Present(() => context.PlaySfx(VanguardSfx.Gift));
            Show(area, moved.Cards.OfType<GiftMarker>());
        });
        // Those of a game shown once it's under way
        foreach(var area in new[] { session.Game.Board.Player1Area, session.Game.Board.Player2Area }) Show(area, MarkersOf(area));
    }

    private static IEnumerable<GiftMarker> MarkersOf(VanguardPlayArea area) => ZoneSnapshot.Of(area.Gifts).Cards.Select(card => card.Card).OfType<GiftMarker>();

    private void Show(VanguardPlayArea area, IEnumerable<GiftMarker> added)
    {
        foreach(var marker in added.ToList())
        {
            if(marker is AccelMarker accel) Add(area, accel.AddedCircle);
            else Mark(area, marker.Circle);
        }
    }

    // Bound at once, as the game may use it right away; seen in step with the board
    private void Add(VanguardPlayArea area, AccelCircle circle)
    {
        var side = driver.SideOf(area);
        var row = driver.AreaViews[area].GetNode<AccelCircles>($"%{nameof(AccelCircles)}");
        var slot = row.Next();
        driver.BindAdded(slot, circle, side);
        driver.ContextFor(side).Present(() => row.Appear(slot, Presenter.Animates(side)));
    }

    private void Mark(VanguardPlayArea area, UnitCircle circle)
    {
        var side = driver.SideOf(area);
        var gifts = MarkersOf(area).Where(marker => marker.Circle.IsSame(circle)).GroupBy(KindOf).ToDictionary(kind => kind.Key, kind => kind.Count());
        var badges = ((CardSlot)driver.ViewOf(circle)).GetNode<GiftBadges>("%Gifts");
        driver.ContextFor(side).Present(() => badges.Show(gifts, Presenter.Animates(side)));
    }

    private static GiftKind KindOf(GiftMarker marker) => marker switch
    {
        ForceIMarker => GiftKind.ForceI,
        ForceIIMarker => GiftKind.ForceII,
        ProtectIIMarker => GiftKind.ProtectII,
        _ => throw new NotSupportedException($"{marker.Name} has no badge on a circle"),
    };

    public void Dispose() => moves.Dispose();
}
