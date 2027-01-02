using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using GdUnit4;
using Orientation = ArC.CardGames.Components.Orientation;

namespace ComponentTests.Board;

/// <summary>The row showing whatever it's given.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class CardDisplayTests : ComponentTestBase
{
    private Task<CardDisplay> Display(int maxCards = 0) => Put<CardDisplay>("res://Games/Shared/Zones/CardDisplay.tscn", 600, display =>
    {
        var line = display.GetNode<CardLine>("%Cards");
        line.CardScale = CardScale;
        line.MaxCards = maxCards;
    });

    private static void Shows(CardDisplay display, IEnumerable<CardBase> cards)
        => SameCards(cards, display.GetNode<CardLine>("%Cards").GetNonEmptyCards().Select(node => node.CurrentCard), "shown");

    // Shows the cards given, in order
    [TestCase]
    public async Task ShowsCards()
    {
        var display = await Display();
        var cards = NewCards(3);
        display.Show(cards);
        Shows(display, cards);
        Check(cards.All(card => display.FindCardNode(card)!.IsFront), "a card is face down");
    }

    // Showing again replaces them; showing none empties it
    [TestCase]
    public async Task ShowsAgain()
    {
        var display = await Display();
        display.Show(NewCards(3));
        var next = NewCards(2);
        display.Show(next);
        Shows(display, next);
        display.Show(Array.Empty<CardBase>());
        Shows(display, []);
    }

    // Shows each card's facing and orientation
    [TestCase]
    public async Task ShowsHowCardsAreTurned()
    {
        var display = await Display();
        var card = NewCards(1)[0];
        display.Show([ new CardSnapshot(card, Facing.DOWN, Orientation.HORIZONTAL) ]);
        await LaidOut();
        var node = display.FindCardNode(card)!;
        Check(!node.IsFront, "the card is face up");
        Near(CardSize.Y, PlaceOf(node).Size.X, "a sideways card's width");
    }

    // As many as its room is fine, one more is an error that changes nothing
    [TestCase]
    public async Task RefusesTooMany()
    {
        var display = await Display(maxCards: 3);
        Same(3, display.Capacity, "capacity");
        var cards = NewCards(3);
        display.Show(cards);
        Fails<InvalidOperationException>(() => display.Show(NewCards(4)), "showing 4 with room for 3");
        Shows(display, cards);
    }

    // A tap reports the card
    [TestCase]
    public async Task ReportsTaps()
    {
        var display = await Display();
        var cards = NewCards(2);
        display.Show(cards);
        await LaidOut();
        List<CardBase> tapped = [];
        display.CardPressed += tapped.Add;
        await Tap(PlaceOf(display.FindCardNode(cards[1])!).GetCenter());
        SameCards([ cards[1] ], tapped, "tapped");
    }

    // A long press reports the card, and isn't a tap
    [TestCase]
    public async Task ReportsLongPresses()
    {
        var display = await Display();
        var cards = NewCards(1);
        display.Show(cards);
        await LaidOut();
        List<CardBase> tapped = [], held = [];
        display.CardPressed += tapped.Add;
        display.CardLongPressed += held.Add;
        await Tap(PlaceOf(display.FindCardNode(cards[0])!).GetCenter(), heldFor: 0.8f);
        SameCards(cards, held, "long pressed");
        SameCards([], tapped, "tapped");
    }
}
