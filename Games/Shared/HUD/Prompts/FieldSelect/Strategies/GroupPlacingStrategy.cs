using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Cards from the row put on one zone that holds several (e.g. a back stage), in the order placed. A tap on the zone
/// places the leftmost one, or a row card is dragged onto it. Placed cards show in the zone after the ones already there
/// (a preview: nothing moves until OK), and a tap on one takes it back.
/// </summary>
public sealed class GroupPlacingStrategy<TCard>(Choosing<TCard> question, ICardSpace space, DropChoice place, ArcDriver driver)
    : PickingStrategy<TCard>(question) where TCard : CardBase
{
    public override IReadOnlyList<ICardSpace> Spaces => [ space ];
    public override IReadOnlyList<CardBase> Row => Unplaced;
    public override bool CanDragRow => HasRoom;

    bool HasRoom => Picked.CanPickMore && Unplaced.Count > 0;
    IReadOnlyList<TCard> Unplaced => Question.Offered.Where(card => !Picked.IsPicked(card)).ToList();

    public override void Offer(InputScope scope)
    {
        if(HasRoom)
        {
            var unplaced = Unplaced;
            scope.Zones([ space ]);
            scope.Drop(space, card => card is TCard dragged && unplaced.ContainsSame(dragged) ? [ place ] : []);
        }
        scope.Cards(space, card => card is TCard shown && Picked.IsPicked(shown));
    }

    public override void Take(IGesture gesture)
    {
        Picked.Toggle(gesture switch
        {
            ZoneClicked => Unplaced[0],
            CardDropped { Card: TCard card } => card,
            CardClicked { Card: TCard card } => card,
            _ => throw new InvalidOperationException($"{nameof(GroupPlacingStrategy<TCard>)} offered no {gesture}"),
        });
        Preview();
    }

    // The zone as it is with the placed cards after its own, until the board is resynced
    private void Preview()
    {
        var shown = driver.ViewOf(space);
        var view = shown as ZoneView
            ?? throw new NotSupportedException($"{((Node)shown).Name} can't preview placed cards: show its zone with a {nameof(ZoneView)}");
        view.Preview(Picked.Picks);
    }

    // The board shows the game again: the cards arrive as moves once answered
    public override void End() => driver.ViewOf(space).Resync();
}
