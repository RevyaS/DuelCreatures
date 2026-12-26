using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Setup;

/// <summary>
/// DON!! picked by tapping what they're on: a tap on the Leader or a Character takes one of those given to it, a tap on one
/// in the cost area takes that one. Once a card's DON!! are all taken, or no more are needed, another tap on it gives them
/// back. A Character's own count shows what it keeps.
/// </summary>
public sealed class GivenDonPickingStrategy(Choosing<CardBase> question, OnePiecePlayArea area, Func<ICardSpace, IZoneView> viewOf, Func<CardBase, CardInPlay?> holderOf)
    : PickingStrategy<CardBase>(question)
{
    public override IReadOnlyList<ICardSpace> Spaces =>
        [ ..new ICardSpace[] { area.Leader, area.CharacterArea, area.DonArea }.Where(zone => Question.Offered.Any(don => ZoneOf(don).IsSame(zone))) ];

    public override void Offer(InputScope scope)
    {
        foreach(var zone in Spaces) scope.Cards(zone, card => CanTake(card) || TakenFrom(card).Any());
        ShowKept(unit => TakenFrom(unit.Card).Count());
    }

    public override void Take(IGesture gesture)
    {
        var card = gesture is CardClicked click ? click.Card : throw new InvalidOperationException($"{nameof(GivenDonPickingStrategy)} offered no {gesture}");
        if(CanTake(card)) Picked.Toggle(On(card).First(don => !Picked.IsPicked(don)));
        else foreach(var don in TakenFrom(card).ToList()) Picked.Toggle(don);
    }

    public override void End() => ShowKept(_ => 0);

    private ICardSpace ZoneOf(CardBase don) => holderOf(don) is { } holder ? holder.Card.IsSame(area.Leader.Card) ? area.Leader : area.CharacterArea : area.DonArea;

    // The offered DON!! a tap on this card is about: those given to it, or itself in the cost area
    private IEnumerable<CardBase> On(CardBase card) => Question.Offered.Where(don => don.IsSame(card) || holderOf(don)?.Card.IsSame(card) == true);
    private IEnumerable<CardBase> TakenFrom(CardBase card) => On(card).Where(Picked.IsPicked);
    private bool CanTake(CardBase card) => Picked.CanPickMore && On(card).Any(don => !Picked.IsPicked(don));

    private void ShowKept(Func<CardInPlay, int> takenFrom)
    {
        foreach(var character in area.CharacterArea.CardsInPlay)
        {
            var state = CharacterState.Of(character);
            if(viewOf(area.CharacterArea).FindCardNode(character.Card) is OnePieceCardComponent node) node.ShowInPlay(state with { Dons = state.Dons - takenFrom(character) });
        }
        viewOf(area.Leader).SetPickNumber(area.Leader.InPlay is { } leader && takenFrom(leader) is > 0 and var taken ? taken : null);
    }
}
