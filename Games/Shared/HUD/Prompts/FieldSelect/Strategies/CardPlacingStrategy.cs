using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// ArC's <see cref="Assigning{TCard, TSpace}"/>: cards from the row placed on spaces of one card each. A tap on a
/// highlighted space places the leftmost card there, or a row card is dragged onto a space it may go to. A placed card
/// shows on its space (a preview: nothing moves until OK), and a tap on it takes it back.
/// </summary>
public sealed class CardPlacingStrategy<TCard, TSpace>(Assigning<TCard, TSpace> question, DropChoice place, ArcDriver driver)
    : FieldSelectStrategy<Placement<TCard, TSpace>>
    where TCard : CardBase
    where TSpace : class, ISingleSpace, ICardDestination<TCard>
{
    readonly List<Placement<TCard, TSpace>> placements = [];

    public override string Prompt => question.Prompt;
    public override IReadOnlyList<ICardSpace> Spaces => question.Spaces;
    public override bool CanCancel => question.CanCancel;
    public override IReadOnlyList<Placement<TCard, TSpace>> Answer => placements;
    public override int Maximum => question.Maximum;
    public override bool CanConfirm => placements.Count >= question.Minimum;

    public override IReadOnlyList<CardBase> Row => Unplaced;
    public override bool CanDragRow => HasRoom;

    bool HasRoom => placements.Count < question.Maximum;
    IReadOnlyList<TCard> Unplaced => question.Cards.Where(card => !placements.Any(placed => ReferenceEquals(placed.Card, card))).ToList();
    // The card a tap on a space places: the leftmost in the row
    TCard? Next => HasRoom ? Unplaced.FirstOrDefault() : null;
    private bool IsFree(TSpace space) => !placements.Any(placed => ReferenceEquals(placed.Space, space));

    public override void Offer(InputScope scope)
    {
        if(Next is { } next) scope.Zones(question.FindSpacesForCard(next).Where(IsFree));
        foreach(var placed in placements) scope.Cards(placed.Space);
        scope.Numbered(placements.Select(placed => (ICardSpace)placed.Space));
        if(!HasRoom) return;
        var unplaced = Unplaced;
        foreach(var space in question.Spaces.Where(IsFree))
        {
            scope.Drop(space, card => card is TCard dragged && Refs.Has(unplaced, dragged) && question.CanPlace(dragged, space) ? [ place ] : []);
        }
    }

    public override void Take(IGesture gesture)
    {
        switch(gesture)
        {
            case ZoneClicked { Zone: TSpace space } when Next is { } next:
                Place(next, space);
                break;
            case CardDropped { Card: TCard card, To: TSpace space }:
                Place(card, space);
                break;
            case CardClicked { Zone: var zone }:
                placements.RemoveAll(placed => ReferenceEquals(placed.Space, zone));
                driver.ViewOf(zone).Resync();
                break;
            default:
                throw new InvalidOperationException($"{nameof(CardPlacingStrategy<TCard, TSpace>)} offered no {gesture}");
        }
    }

    // Shows card on space, until the board is resynced
    private void Place(TCard card, TSpace space)
    {
        placements.Add(new(card, space));
        var view = driver.ViewOf(space) as CardArea
            ?? throw new NotSupportedException($"{((Node)driver.ViewOf(space)).Name} can't preview a placed card: show its zone with a {nameof(CardArea)}");
        view.ClearCard();
        var node = CardScenes.Create(card);
        node.IsFront = true;
        view.AddCard(node);
    }

    // The board shows the game again: the placements arrive as moves once answered
    public override void End()
    {
        foreach(var space in question.Spaces) driver.ViewOf(space).Resync();
    }
}
