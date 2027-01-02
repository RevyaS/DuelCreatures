using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using GdUnit4;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

namespace ComponentTests.Board;

/// <summary>The row itself: how cards fit, with and without MaxCards.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class CardLineTests : ComponentTestBase
{
    private Task<CardLine> Line(float width, Action<CardLine>? setUp = null) => Put<CardLine>("res://Games/Shared/Zones/CardLine.tscn", width, line =>
    {
        line.CardScale = CardScale;
        line.Spacing = 0;
        setUp?.Invoke(line);
    });

    private async Task<List<CardBase>> Fill(CardLine line, int count)
    {
        var cards = NewCards(count);
        foreach(var card in cards) line.AddCard(CardScenes.Create(card));
        await LaidOut();
        return cards;
    }

    private static IEnumerable<CardBase> Shown(CardLine line) => line.GetNonEmptyCards().Select(node => node.CurrentCard);
    private static List<Rect2> Places(CardLine line) => line.GetNonEmptyCards().Select(PlaceOf).ToList();

    // Starts empty, without the scene's sample cards
    [TestCase]
    public async Task StartsEmpty()
    {
        var line = await Line(600);
        Same(0, line.GetNonEmptyCards().Count(), "cards");
    }

    // Only the card on top keeps its stats when asked, also after it leaves
    [TestCase]
    public async Task StatsOnTopCardOnly()
    {
        var line = await Line(600, line => line.StatsOnTopCardOnly = true);
        var cards = await Fill(line, 3);
        Check(line.GetNonEmptyCards().Select(node => node.ShowsStats).SequenceEqual([ false, false, true ]), "not only the top card shows its stats");
        line.RemoveCard(cards[2]);
        Check(line.GetNonEmptyCards().Select(node => node.ShowsStats).SequenceEqual([ false, true ]), "the new top card doesn't show its stats");
        line.StatsOnTopCardOnly = false;
        Check(line.GetNonEmptyCards().All(node => node.ShowsStats), "a card doesn't show its stats");
    }

    // Is one card tall when empty
    [TestCase]
    public async Task KeepsItsHeight()
    {
        var line = await Line(600);
        var empty = line.Size.Y;
        Check(empty >= CardSize.Y, $"an empty line is {empty} tall, a card {CardSize.Y}");
        await Fill(line, 1);
        Near(empty, line.Size.Y, "height with a card");
    }

    // No limit: cards that fit sit side by side
    [TestCase]
    public async Task FittingCardsDontOverlap()
    {
        var line = await Line(600);
        await Fill(line, 3);
        var places = Places(line);
        for(int i = 1; i < places.Count; i++) Near(places[i - 1].End.X, places[i].Position.X, $"card {i + 1}'s left edge");
    }

    // No limit: cards that don't fit overlap, and the line keeps its width
    [TestCase]
    public async Task CardsOverlapToFit()
    {
        var line = await Line(600);
        await Fill(line, 10);
        Same(600f, line.Size.X, "the line's width");
        Inside(line);
        // Rounded down to whole pixels per gap, so it may end a little early
        Near(line.GetGlobalRect().End.X, Places(line)[^1].End.X, "the last card's right edge", within: 12);
    }

    // No limit: 60 cards still fit, each partly visible
    [TestCase]
    public async Task ManyCardsFit()
    {
        var line = await Line(600);
        await Fill(line, 60);
        Same(600f, line.Size.X, "the line's width");
        Inside(line);
        var places = Places(line);
        for(int i = 1; i < places.Count; i++) Check(places[i].Position.X > places[i - 1].Position.X, $"card {i} is fully covered");
    }

    private static void Inside(CardLine line)
    {
        var (room, places) = (line.GetGlobalRect(), Places(line));
        Check(places[0].Position.X >= room.Position.X - 0.5f && places[^1].End.X <= room.End.X + 0.5f,
            $"the cards take {places[0].Position.X} to {places[^1].End.X}, the line {room.Position.X} to {room.End.X}");
    }

    // No limit: cards spread out again as others leave
    [TestCase]
    public async Task CardsSpreadOutAgain()
    {
        var line = await Line(600);
        var cards = await Fill(line, 10);
        foreach(var card in cards.Skip(3)) line.RemoveCard(card);
        await LaidOut();
        var places = Places(line);
        Near(places[0].End.X, places[1].Position.X, "the second card's left edge");
    }

    // No limit: a line made wider overlaps less
    [TestCase]
    public async Task ResizingFitsAgain()
    {
        var line = await Line(600);
        await Fill(line, 10);
        line.Size = new(900, line.Size.Y);
        await LaidOut();
        Inside(line);
        Near(line.GetGlobalRect().End.X, Places(line)[^1].End.X, "the last card's right edge", within: 12);
    }

    // MaxCards: as wide empty as full
    [TestCase]
    public async Task FixedRoomNeverChanges()
    {
        foreach(var spacing in new[] { 0f, -0.37f, 0.2f })
        {
            var line = await Line(0, line => { line.MaxCards = 4; line.Spacing = spacing; });
            var empty = line.Size;
            Check(empty.X >= CardSize.X, $"an empty line of 4 is {empty.X} wide");
            for(int i = 1; i <= 4; i++)
            {
                await Fill(line, 1);
                Same(empty, line.Size, $"size with {i} of 4 cards, Spacing {spacing}");
            }
        }
    }

    // MaxCards: one card more widens it, until one leaves
    [TestCase]
    public async Task OneMoreIsTemporary()
    {
        var line = await Line(0, line => line.MaxCards = 3);
        var room = line.Size.X;
        var cards = await Fill(line, 4);
        Same(4, line.GetNonEmptyCards().Count(), "cards shown");
        Check(line.GetCombinedMinimumSize().X > room, "the fourth card has no room");
        line.RemoveCard(cards[0]);
        await LaidOut();
        Same(room, line.GetCombinedMinimumSize().X, "width once a card left");
    }

    // RoomForRested: resting every card doesn't widen it
    [TestCase]
    public async Task RestingKeepsTheWidth()
    {
        // Room for all of them, and for fewer: then the cards overlap once more are rested
        foreach(var room in new[] { 3, 2 })
        {
            var line = await Line(0, line => { line.MaxCards = 3; line.RoomForRested = room; });
            await Fill(line, 3);
            var standing = line.Size;
            var rested = 0;
            foreach(var node in line.GetNonEmptyCards().ToList())
            {
                line.Turn(node, Orientation.HORIZONTAL);
                Same(Orientation.HORIZONTAL, line.OrientationOf(node), "orientation");
                rested++;
                await LaidOut();
                Same(standing, line.Size, $"size with {rested} rested and room for {room}");
                var places = Places(line);
                Same(rested > room, places.Zip(places.Skip(1)).Any(pair => pair.First.End.X > pair.Second.Position.X + 1), $"overlap with {rested} rested and room for {room}");
            }
        }
    }

    // Alignment places the cards in the room
    [TestCase]
    public async Task AlignmentPlacesCards()
    {
        foreach(var alignment in Enum.GetValues<BoxContainer.AlignmentMode>())
        {
            var line = await Line(0, line => { line.MaxCards = 4; line.Alignment = alignment; });
            await Fill(line, 1);
            var (room, place) = (line.GetGlobalRect(), Places(line)[0]);
            switch(alignment)
            {
                case BoxContainer.AlignmentMode.Begin: Near(room.Position.X, place.Position.X, "left edge", within: 4); break;
                case BoxContainer.AlignmentMode.Center: Near(room.GetCenter().X, place.GetCenter().X, "center"); break;
                case BoxContainer.AlignmentMode.End: Near(room.End.X, place.End.X, "right edge", within: 4); break;
            }
        }
    }

    // A card flies to where it ends up, for each alignment
    [TestCase]
    public async Task NextPlaceIsRight()
    {
        foreach(var alignment in Enum.GetValues<BoxContainer.AlignmentMode>())
        {
            var line = await Line(0, line => { line.MaxCards = 3; line.Alignment = alignment; line.Spacing = -0.2f; });
            for(int i = 1; i <= 3; i++)
            {
                var expected = line.GetCardTransform(null).Origin;
                var card = (await Fill(line, 1))[0];
                var actual = line.GetCardTransform(card).Origin;
                Check(expected.DistanceTo(actual) <= 2, $"{alignment}, card {i}: flies to {expected}, ends up at {actual}");
            }
        }
    }

    // A card can be added at a place; a place too far is the end
    [TestCase]
    public async Task AddsAtAPlace()
    {
        var line = await Line(600);
        var cards = await Fill(line, 2);
        var added = NewCards(3);
        line.AddCard(CardScenes.Create(added[0]), 0);
        line.AddCard(CardScenes.Create(added[1]), 2);
        line.AddCard(CardScenes.Create(added[2]), 99);
        SameCards([ added[0], cards[0], added[1], cards[1], added[2] ], Shown(line), "order");
    }

    // Removes the very card asked for, not an equal one
    [TestCase]
    public async Task RemovesByReference()
    {
        var line = await Line(600);
        var first = NewCards(1)[0];
        var twin = first with {};
        line.AddCard(CardScenes.Create(first));
        line.AddCard(CardScenes.Create(twin));
        line.RemoveCard(twin);
        SameCards([ first ], Shown(line), "left in the line");
    }

    // Removing a card it doesn't hold is an error
    [TestCase]
    public async Task RemovingAnotherFails()
    {
        var line = await Line(600);
        await Fill(line, 1);
        Fails<InvalidOperationException>(() => line.RemoveCard(NewCards(1)[0]), "removing a card it doesn't hold");
    }

    // ShowCount counts the cards
    [TestCase]
    public async Task CountsCards()
    {
        var line = await Line(600, line => line.ShowCount = true);
        var count = line.GetNode<Label>("%CardCount");
        Check(count.Visible, "the count is hidden");
        Same("0", count.Text, "count when empty");
        var cards = await Fill(line, 3);
        Same("3", count.Text, "count");
        line.RemoveCard(cards[0]);
        Same("2", count.Text, "count after one left");
    }

    // CardScale resizes the cards
    [TestCase]
    public async Task ScalesCards()
    {
        var line = await Line(600);
        await Fill(line, 1);
        line.CardScale = CardScale / 2;
        await LaidOut();
        Near(CardSize.X / 2, Places(line)[0].Size.X, "width at half the scale");
    }

    // Only the cards allowed can be dragged
    [TestCase]
    public async Task DragsOnlyAllowed()
    {
        var line = await Line(600);
        var cards = await Fill(line, 2);
        line.CanDragCard = node => node.CurrentCard.IsSame(cards[0]);
        bool Drags(Card node) => node.GetParent<CardContainer>().Draggable;
        Check(line.GetNonEmptyCards().All(node => !Drags(node)), "a card is draggable though the line isn't");
        line.Draggable = true;
        Check(Drags(line.FindCardNode(cards[0])!), "the allowed card isn't draggable");
        Check(!Drags(line.FindCardNode(cards[1])!), "the other card is draggable");
    }
}
