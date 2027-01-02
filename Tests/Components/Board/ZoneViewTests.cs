using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using GdUnit4;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

namespace ComponentTests.Board;

/// <summary>The row driven by an ArC zone: its changes, previews and input. Changes are applied without animations.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class ZoneViewTests : ComponentTestBase
{
    static readonly CardMove Move = new(nameof(ZoneViewTests));

    private Task<ZoneView> View(GroupSpace? zone, Action<CardLine>? setUp = null, float width = 600, Action<ZoneView>? setUpView = null)
        => Put<ZoneView>("res://Games/Shared/Board/Zones/ZoneView.tscn", width, view =>
        {
            var line = Line(view);
            line.CardScale = CardScale;
            setUp?.Invoke(line);
            setUpView?.Invoke(view);
            if(zone is not null) view.Ready += () => view.Bind(zone);
        });

    private static CardLine Line(ZoneView view) => view.GetNode<CardLine>("%Cards");

    private static TestZone Zone(IEnumerable<CardBase> cards) => TestBoard.ZoneOf([ ..cards ]);

    private static ZoneSnapshot Of(params CardBase[] cards) => new(cards.Select(card => new CardSnapshot(card, Facing.UP)).ToList(), null);

    private static void Shows(ZoneView view, params CardBase[] cards)
        => SameCards(cards, view.Displayed.Cards.Select(card => card.Card), "shown");

    private static Vector2 CenterOf(ZoneView view, CardBase card) => view.CardRect(card)!.Value.GetCenter();

    // Binding shows what the zone holds
    [TestCase]
    public async Task BindingShowsTheZone()
    {
        var cards = NewCards(3);
        FaceDown(cards[1]);
        var zone = Zone(cards);
        var view = await View(zone);
        Check(zone.IsSame(view.Space), "Space isn't the zone");
        Check(ZoneDesync.Describe(view) is null, ZoneDesync.Describe(view) ?? "");
        Same(Facing.DOWN, view.Displayed.Cards[1].Facing, "the face-down card");
    }

    // Aiming at one card marks that card, not the row
    [TestCase]
    public async Task TargetsOneCard()
    {
        var cards = NewCards(3);
        var view = await View(Zone(cards));
        view.SetTargeted(cards[1]);
        await LaidOut();
        var block = view.Descendants<ColorRect>().Single(rect => rect.Name == "Target");
        var (shown, card) = (block.GetGlobalRect(), view.CardRect(cards[1])!.Value);
        Near(card.Position.X, shown.Position.X, "left of the mark");
        Near(card.Position.Y, shown.Position.Y, "top of the mark");
        Near(card.Size.X, shown.Size.X, "width of the mark");
        view.SetTargeted((CardBase?)null);
        Check(!block.IsVisibleInTree(), "the mark stays");
    }

    // Binding to another zone shows only that one
    [TestCase]
    public async Task BindsAgain()
    {
        var view = await View(Zone(NewCards(3)));
        var other = NewCards(1);
        view.Bind(Zone(other));
        Shows(view, [.. other]);
    }

    // A card arrives at its place in the zone
    [TestCase]
    public async Task ArrivesAtItsPlace()
    {
        var c = NewCards(3);
        var view = await View(Zone([ c[0], c[1] ]));
        view.Apply(new ZoneCardsArrived([ c[2] ], null, Move, Of(c[0], c[2], c[1])), null);
        Shows(view, c[0], c[2], c[1]);
    }

    // A bloom on a full zone: the new card arrives before the old one leaves
    [TestCase]
    public async Task BloomsWhenFull()
    {
        var c = NewCards(3);
        var view = await View(Zone([ c[0], c[1] ]), line => line.MaxCards = 2, width: 0);
        var room = view.Size.X;
        view.Apply(new ZoneCardsArrived([ c[2] ], null, Move, Of(c[2], c[0], c[1])), null);
        view.Apply(new ZoneCardsLeft([ c[0] ], null, Of(c[2], c[1])), null);
        await LaidOut();
        Shows(view, c[2], c[1]);
        Same(room, view.Size.X, "width");
    }

    // Several cards leave together
    [TestCase]
    public async Task SeveralLeave()
    {
        var c = NewCards(4);
        var view = await View(Zone(c));
        view.Apply(new ZoneCardsLeft([ c[0], c[2] ], null, Of(c[1], c[3])), null);
        Shows(view, c[1], c[3]);
    }

    // A card is flipped and rested in place
    [TestCase]
    public async Task TurnsInPlace()
    {
        var c = NewCards(2);
        var view = await View(Zone(c));
        var after = new ZoneSnapshot([ new(c[0], Facing.UP), new(c[1], Facing.DOWN, Orientation.HORIZONTAL) ], null);
        view.Apply(new ZoneCardTurned(c[1], after), null);
        Check(ZoneDesync.Describe(view, after) is null, ZoneDesync.Describe(view, after) ?? "");
        view.Apply(new ZoneCardTurned(c[1], Of(c[0], c[1])), null);
        Check(ZoneDesync.Describe(view, Of(c[0], c[1])) is null, "it wasn't turned back");
    }

    // A hidden zone: cards stay face down, also when flipped up
    [TestCase]
    public async Task HiddenStaysHidden()
    {
        var c = NewCards(2);
        var view = await View(Zone([ c[0] ]), setUpView: view => view.SetHidden(true));
        view.Apply(new ZoneCardsArrived([ c[1] ], null, Move, Of(c[0], c[1])), null);
        view.Apply(new ZoneCardTurned(c[0], Of(c[0], c[1])), null);
        Check(view.Displayed.Cards.All(card => !card.IsFaceUp), "a card is face up");
        Check(ZoneDesync.Describe(view, Of(c[0], c[1])) is null, "hidden cards count as a desync");
    }

    // AlwaysShowCards: a hidden hand shows its cards, also those arriving later
    [TestCase]
    public async Task AlwaysShowsCards()
    {
        var c = NewCards(2);
        var view = await View(Zone([ c[0] ]), setUpView: view => view.SetHidden(true));
        view.AlwaysShowCards = true;
        view.Apply(new ZoneCardsArrived([ c[1] ], null, Move, Of(c[0], c[1])), null);
        Check(view.Displayed.Cards.All(card => card.IsFaceUp), "a card is face down");
        Check(!view.HideCards, "it still counts as hidden");
    }

    // A card leaving that it doesn't show is an error
    [TestCase]
    public async Task UnknownLeavingFails()
    {
        var view = await View(Zone(NewCards(1)));
        Fails<InvalidOperationException>(() => view.Apply(new ZoneCardsLeft(NewCards(1), null, Of()), null), "an unknown card leaving");
    }

    // A change it can't show is an error
    [TestCase]
    public async Task UnknownChangeFails()
    {
        var view = await View(Zone(NewCards(1)));
        Fails<NotSupportedException>(() => view.Apply(new ZoneShuffled(Of()), null), "a shuffle");
    }

    // Presented says what the zone holds after a change
    [TestCase]
    public async Task RaisesPresented()
    {
        var c = NewCards(2);
        var view = await View(Zone([ c[0] ]));
        List<ZoneSnapshot> presented = [];
        view.Presented += presented.Add;
        var after = Of(c[0], c[1]);
        view.Apply(new ZoneCardsArrived([ c[1] ], null, Move, after), null);
        Same(1, presented.Count, "times raised");
        Check(after.IsSame(presented[0]), "it says something else than the change");
    }

    // A preview shows after the zone's cards and leaves the zone alone
    [TestCase]
    public async Task Previews()
    {
        var c = NewCards(3);
        FaceDown(c[2]);
        var zone = Zone([ c[0] ]);
        var view = await View(zone);
        view.Preview([ c[1], c[2] ]);
        Shows(view, c[0], c[1], c[2]);
        Check(view.FindCardNode(c[2])!.IsFront, "a placed card is face down");
        SameCards([ c[0] ], zone.Cards, "in the zone");
    }

    // A new preview replaces the last; Resync ends it
    [TestCase]
    public async Task PreviewIsReplaced()
    {
        var c = NewCards(3);
        var view = await View(Zone([ c[0] ]));
        view.Preview([ c[1] ]);
        view.Preview([ c[2] ]);
        Shows(view, c[0], c[2]);
        view.Preview([]);
        Shows(view, c[0]);
        view.Preview([ c[1] ]);
        view.Resync();
        Shows(view, c[0]);
    }

    // Capacity is MaxCards, or none
    [TestCase]
    public async Task TellsItsCapacity()
    {
        IZoneView fixedRoom = await View(null, line => line.MaxCards = 5);
        IZoneView anyNumber = await View(null);
        Same(5, fixedRoom.Capacity, "with MaxCards 5");
        Same(null, anyNumber.Capacity, "without MaxCards");
    }

    // Its sleeve goes on every card, also later ones
    [TestCase]
    public async Task SleevesEveryCard()
    {
        var c = NewCards(2);
        var view = await View(Zone([ c[0] ]));
        var sleeve = new ColorSleeveInfo { Color = Colors.Red };
        view.UseSleeve(sleeve);
        view.Apply(new ZoneCardsArrived([ c[1] ], null, Move, Of(c[0], c[1])), null);
        foreach(var card in c) Check(sleeve.IsSame(view.FindCardNode(card)!.SleeveInfo), $"{card.Name} has another sleeve");
    }

    // The highlight outlines only the cards allowed, and goes away
    [TestCase]
    public async Task Highlights()
    {
        var c = NewCards(2);
        var view = await View(Zone(c));
        view.SetHighlight(true, card => card.IsSame(c[0]));
        Check(view.GetNode<ReferenceRect>("Highlight").Visible, "the zone isn't highlighted");
        Check(view.FindCardNode(c[0])!.Outline is not null, "the allowed card isn't outlined");
        Check(view.FindCardNode(c[1])!.Outline is null, "the other card is outlined");
        view.SetHighlight(false, null);
        Check(!view.GetNode<ReferenceRect>("Highlight").Visible && view.FindCardNode(c[0])!.Outline is null, "it's still highlighted");
    }

    // Being targeted shows and hides a block
    [TestCase]
    public async Task ShowsTargeted()
    {
        var view = await View(Zone(NewCards(1)));
        view.SetTargeted(true);
        Check(view.GetNode<ColorRect>("TargetOver/Target").Visible, "no block is shown");
        view.SetTargeted(false);
        Check(!view.GetNode<ColorRect>("TargetOver/Target").Visible, "the block stays");
    }

    // Finds the card under a point
    [TestCase]
    public async Task FindsCardUnderPoint()
    {
        var c = NewCards(2);
        var view = await View(Zone(c));
        foreach(var card in c) Check(card.IsSame(view.CardAt(CenterOf(view, card))), $"another card is found on {card.Name}");
        Check(view.CardAt(view.GetGlobalRect().End - new Vector2(5, 20)) is null, "a card is found on empty space");
    }

    // Where cards overlap, the one on top is under the point
    [TestCase]
    public async Task FindsTopCard()
    {
        var c = NewCards(2);
        var view = await View(Zone(c), line => line.Spacing = -0.5f);
        // On the second card's left part, which covers the first card's right part
        var point = view.CardRect(c[1])!.Value.Position + new Vector2(CardSize.X * 0.25f, CardSize.Y / 2);
        Check(view.CardRect(c[0])!.Value.HasPoint(point), "the cards don't overlap there");
        Check(c[1].IsSame(view.CardAt(point)), "the covered card is found, not the one on top");
    }

    // A tap reports the card
    [TestCase]
    public async Task ReportsTaps()
    {
        var c = NewCards(2);
        var view = await View(Zone(c));
        List<CardBase?> clicked = [];
        view.Clicked += (_, card) => clicked.Add(card);
        await Tap(CenterOf(view, c[1]));
        Check(clicked.Count == 1 && c[1].IsSame(clicked[0]), $"{clicked.Count} click(s), on {clicked.FirstOrDefault()?.Name ?? "no card"}");
    }

    // A long press reports the card
    [TestCase]
    public async Task ReportsLongPresses()
    {
        var c = NewCards(1);
        var view = await View(Zone(c));
        List<CardBase?> held = [];
        view.LongPressed += (_, card) => held.Add(card);
        await Tap(CenterOf(view, c[0]), heldFor: 0.8f);
        Check(held.Count == 1 && c[0].IsSame(held[0]), $"{held.Count} long press(es)");
    }

    // A tap beside its cards reports the zone itself, once; a tap on a card only the card
    [TestCase]
    public async Task ReportsSpaceBesideCards()
    {
        var c = NewCards(1);
        var view = await View(Zone(c));
        List<CardBase?> clicked = [];
        view.Clicked += (_, card) => clicked.Add(card);
        await Tap(view.GetGlobalRect().End - new Vector2(5, 20));
        await Tap(CenterOf(view, c[0]));
        Check(clicked.Count == 2 && clicked[0] is null && c[0].IsSame(clicked[1]), $"{clicked.Count} click(s) reported");
    }

    // A tap on an empty zone reports the zone itself: it places the leftmost card on an empty back stage (docs/games/Shared.md)
    [TestCase]
    public async Task ReportsEmptySpace()
    {
        var view = await View(Zone([]));
        List<CardBase?> clicked = [];
        view.Clicked += (_, card) => clicked.Add(card);
        await Tap(view.GetGlobalRect().GetCenter());
        Check(clicked.Count == 1 && clicked[0] is null, $"{clicked.Count} click(s) reported");
    }

    private async Task<(ZoneView From, ZoneView To, CardBase Card)> TwoZones()
    {
        var card = NewCards(1)[0];
        var from = await View(Zone([ card ]));
        var to = await View(Zone([]));
        to.Position = new(40, 400);
        from.SetDraggable(_ => true);
        await LaidOut();
        return (from, to, card);
    }

    // A card dragged onto a zone that takes it is dropped there
    [TestCase]
    public async Task TakesDrops()
    {
        var (from, to, card) = await TwoZones();
        var choice = new DropChoice("Place");
        List<(CardBase Card, DropChoice Choice)> dropped = [];
        to.CardDropped += (_, taken, chosen, _) => dropped.Add((taken, chosen));
        to.OfferDrop(new((_, _) => [ choice ]));
        await Drag(CenterOf(from, card), to.GetGlobalRect().GetCenter());
        Check(dropped.Count == 1 && card.IsSame(dropped[0].Card) && choice.IsSame(dropped[0].Choice), $"{dropped.Count} drop(s)");
    }

    // A zone that no longer takes cards gets no drop
    [TestCase]
    public async Task RefusesDrops()
    {
        var (from, to, card) = await TwoZones();
        var drops = 0;
        to.CardDropped += (_, _, _, _) => drops++;
        to.OfferDrop(new((_, _) => [ new DropChoice("Place") ]));
        to.OfferDrop(null);
        await Drag(CenterOf(from, card), to.GetGlobalRect().GetCenter());
        Same(0, drops, "drops");
        Check(!from.FindCardNode(card)!.CurrentlyDragged, "the card didn't come back");
    }

    // ShowWhileHolding shows it only while it holds cards
    [TestCase]
    public async Task ShowsWhileHolding()
    {
        var c = NewCards(1);
        var view = await View(Zone([]), setUpView: view => view.AddChild(new ShowWhileHolding { FadeTime = 0 }));
        Same(0f, view.Modulate.A, "opacity when empty");
        view.Apply(new ZoneCardsArrived(c, null, Move, Of(c[0])), null);
        Same(1f, view.Modulate.A, "opacity with a card");
        view.Apply(new ZoneCardsLeft(c, null, Of()), null);
        Same(0f, view.Modulate.A, "opacity once it left");
    }
}
