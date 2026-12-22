using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Cards on the field picked with a tap each (in zones of one card or several), counted; a tap on a picked one drops it,
/// then OK. Exactly one: the tap answers, unless <paramref name="confirmsOne"/>. One at most: a tap on another card moves
/// the pick. With a <paramref name="row"/> (e.g. the cheer to attach), it shows what each pick takes: a tap on a target
/// picks it for the leftmost card left in the row, or a row card is dragged onto a target.
/// </summary>
public sealed class FieldCardPickingStrategy<TCard>(Choosing<TCard> question, IReadOnlyList<CardBase>? row, bool confirmsOne, ArcDriver driver, Color dropTint)
    : PickingStrategy<TCard>(question) where TCard : CardBase
{
    readonly Dictionary<TCard, ICardSpace> zoneOf = question.Offered
        .ToDictionary(target => target, target => ZoneShowing(driver, target), (IEqualityComparer<TCard>)ReferenceEqualityComparer.Instance);

    public override IReadOnlyList<ICardSpace> Spaces => zoneOf.Values.Distinct(ReferenceEqualityComparer.Instance).Cast<ICardSpace>().ToList();
    public override bool AnswersOnPick => AsksExactlyOne && !confirmsOne;

    public override IReadOnlyList<CardBase>? Row => row?.Skip(Picked.Count).ToList();
    public override bool CanDragRow => HasRoom;

    bool HasRoom => Picked.CanTakeAnother && (row is null || Picked.Maximum == 1 || Picked.Count < row.Count);

    public override void Offer(InputScope scope)
    {
        foreach(var zone in Spaces)
        {
            scope.Cards(zone, card => card is TCard target && Refs.Has(Question.Offered, target) && (HasRoom || Picked.IsPicked(target)));
        }
        scope.Numbered(Picked.Picks.Select(target => zoneOf[target]).OfType<ISingleSpace>());
    }

    public override IReadOnlyList<CardOnCardDrop> OfferDrops()
        => row is null || !HasRoom ? [] : Question.Offered.Where(target => !Picked.IsPicked(target))
            .Select(target => new CardOnCardDrop(NodeShowing(target), target, dragged => Refs.Has(row, dragged), dropTint)).ToList();

    public override void Take(IGesture gesture) => Picked.Take(gesture switch
    {
        CardClicked { Card: TCard card } => card,
        DroppedOnCard { Onto: TCard target } => target,
        _ => throw new InvalidOperationException($"{nameof(FieldCardPickingStrategy<TCard>)} offered no {gesture}"),
    });

    private static ICardSpace ZoneShowing(ArcDriver driver, CardBase card)
        => driver.Views.FirstOrDefault(view => view.Displayed.Cards.Any(shown => ReferenceEquals(shown.Card, card)))?.Space
            ?? throw new InvalidOperationException($"{card} isn't shown on the board, so it can't be picked on the field");

    private Card NodeShowing(TCard card)
    {
        var view = (Node)driver.ViewOf(zoneOf[card]);
        return view.Descendants<Card>().FirstOrDefault(node => ReferenceEquals(node.CurrentCard, card))
            ?? throw new InvalidOperationException($"{card} has no card node in {view.Name}");
    }
}
