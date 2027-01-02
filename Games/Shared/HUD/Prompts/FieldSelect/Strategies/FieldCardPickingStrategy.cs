using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Cards on the field picked with a tap each (in zones of one card or several), counted; a tap on a picked one drops it,
/// then OK. Exactly one: the tap answers. One at most: a tap on another card moves
/// the pick. With a <paramref name="row"/> (e.g. the cheer to attach), it shows what each pick takes: a tap on a target
/// picks it for the leftmost card left in the row, or a row card is dragged onto a target.
/// With <paramref name="confirmation"/>, for a question of exactly one: the card is only selected, until it's confirmed.
/// </summary>
public sealed class FieldCardPickingStrategy<TCard>(Choosing<TCard> question, IReadOnlyList<CardBase>? row, ArcDriver driver, Color dropTint, string? declineText = null,
    SelectThenConfirm? confirmation = null)
    : PickingStrategy<TCard>(question) where TCard : CardBase
{
    readonly Dictionary<TCard, ICardSpace> zoneOf = question.Offered
        .ToDictionary(target => target, target => ZoneShowing(driver, target), (IEqualityComparer<TCard>)ReferenceEqualityComparer.Instance);

    public override IReadOnlyList<ICardSpace> Spaces => zoneOf.Values.Distinct(ReferenceEqualityComparer.Instance).Cast<ICardSpace>().ToList();
    public override bool AnswersOnPick => AsksExactlyOne && confirmation is null;
    public override bool ShowsCount => confirmation is null;
    public override string? ConfirmText => confirmation?.ConfirmText;
    public override string? DeclineText => declineText;

    // Only selected, the row card stays, to be dragged onto another
    public override IReadOnlyList<CardBase>? Row => confirmation is null ? row?.Skip(Picked.Count).ToList() : row;
    public override bool CanDragRow => HasRoom;

    bool HasRoom => Picked.CanTakeAnother && (row is null || Picked.Maximum == 1 || Picked.Count < row.Count);

    public override void Offer(InputScope scope)
    {
        foreach(var zone in Spaces)
        {
            scope.Cards(zone, card => card is TCard target && Question.Offered.ContainsSame(target) && (HasRoom || Picked.IsPicked(target)));
        }
        if(confirmation is not null)
        {
            foreach(var target in Picked.Picks) scope.Selected(zoneOf[target], target, confirmation.SelectedText);
            return;
        }
        scope.Numbered(Picked.Picks.Select(target => zoneOf[target]).OfType<ISingleSpace>());
    }

    public override IReadOnlyList<CardOnCardDrop> OfferDrops()
        => row is null || !HasRoom ? [] : Question.Offered.Where(target => !Picked.IsPicked(target))
            .Select(target => new CardOnCardDrop(NodeShowing(target), target, dragged => row.ContainsSame(dragged), dropTint)).ToList();

    public override void Take(IGesture gesture)
    {
        var card = gesture switch
        {
            CardClicked { Card: TCard clicked } => clicked,
            DroppedOnCard { Onto: TCard target } => target,
            _ => throw new InvalidOperationException($"{nameof(FieldCardPickingStrategy<TCard>)} offered no {gesture}"),
        };
        if(confirmation is null)
        {
            Picked.Take(card);
            return;
        }
        // Tapped again, it stays selected: the tap is to read it
        if(!Picked.IsPicked(card)) Picked.Take(card);
        if(gesture is CardClicked) confirmation.Read(new CardDetail(card, zoneOf[card], []));
    }

    private static ICardSpace ZoneShowing(ArcDriver driver, CardBase card)
        => driver.Views.FirstOrDefault(view => view.Displayed.Cards.Any(shown => shown.Card.IsSame(card)))?.Space
            ?? throw new InvalidOperationException($"{card} isn't shown on the board, so it can't be picked on the field");

    private Card NodeShowing(TCard card)
    {
        var view = (Node)driver.ViewOf(zoneOf[card]);
        return view.Descendants<Card>().FirstOrDefault(node => node.CurrentCard.IsSame(card))
            ?? throw new InvalidOperationException($"{card} has no card node in {view.Name}");
    }
}
