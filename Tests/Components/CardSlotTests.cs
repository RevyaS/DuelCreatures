using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using GdUnit4;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

/// <summary>The zone of one card driven by ArC, in its scenes: card-shaped, square, and a Vanguard unit circle. Changes are applied without animations.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class CardSlotTests : ComponentTestBase
{
    const string Slot = "res://Games/Shared/Board/Zones/CardSlot.tscn";
    const string Box = "res://Games/Shared/Board/Zones/CardBox.tscn";
    const string UnitCircle = "res://Games/Vanguard/Board/Zones/UnitCircleZone.tscn";

    static readonly CardMove Move = new(nameof(CardSlotTests));

    private Task<CardSlot> View(TestSlot? zone, string scene = Slot) => Put<CardSlot>(scene, 0, view =>
    {
        view.CardScale = CardScale;
        if(zone is not null) view.Ready += () => view.Bind(zone);
    });

    private static TestSlot Zone(CardBase? card = null)
    {
        var zone = new TestSlot();
        if(card is not null) zone.Assign(card);
        return zone;
    }

    private static ZoneSnapshot Of(CardBase? card, Orientation orientation = Orientation.VERTICAL, Facing facing = Facing.UP)
        => new(card is null ? [] : [ new(card, facing) ], orientation);

    private static void Shows(CardSlot view, params CardBase[] cards)
        => SameCards(cards, view.Displayed.Cards.Select(card => card.Card), "shown");

    // Binding shows what the zone holds, as it's turned
    [TestCase]
    public async Task BindingShowsTheZone()
    {
        var card = NewCards(1)[0];
        card.FaceDown();
        var zone = Zone(card);
        zone.Orientation = Orientation.HORIZONTAL;
        var view = await View(zone, Box);
        Check(ReferenceEquals(zone, view.Space), "Space isn't the zone");
        Shows(view, card);
        Check(ZoneDesync.Describe(view) is null, ZoneDesync.Describe(view) ?? "");
    }

    // The editor's sample card doesn't stay in an empty zone
    [TestCase]
    public async Task ShowsAnEmptyZone()
    {
        var view = await View(Zone());
        Shows(view);
    }

    // A card arrives, another takes its place, and leaves
    [TestCase]
    public async Task FollowsTheZone()
    {
        var c = NewCards(2);
        var view = await View(Zone());
        view.Apply(new ZoneCardsArrived([ c[0] ], null, Move, Of(c[0])), null);
        Shows(view, c[0]);
        view.Apply(new ZoneCardsArrived([ c[1] ], null, Move, Of(c[1])), null);
        Shows(view, c[1]);
        view.Apply(new ZoneCardsLeft([ c[1] ], null, Of(null)), null);
        Shows(view);
    }

    // Two cards at once is an error
    [TestCase]
    public async Task SeveralArrivingFails()
    {
        var c = NewCards(2);
        var view = await View(Zone());
        Fails<InvalidOperationException>(() => view.Apply(new ZoneCardsArrived(c, null, Move, Of(c[1])), null), "two cards arriving");
    }

    // A card-shaped slot refuses a sideways card, and says what to use
    [TestCase]
    public async Task RefusesSideways()
    {
        var card = NewCards(1)[0];
        var view = await View(Zone(card));
        Fails<InvalidOperationException>(() => view.Apply(new ZoneCardTurned(card, Of(card, Orientation.HORIZONTAL)), null), "a sideways card");
    }

    // In the square scenes a card lies sideways without changing the layout
    [TestCase(Box)]
    [TestCase(UnitCircle)]
    public async Task RestsWithoutGrowing(string scene)
    {
        var card = NewCards(1)[0];
        var view = await View(Zone(card), scene);
        var size = view.Size;
        var after = Of(card, Orientation.HORIZONTAL);
        view.Apply(new ZoneCardTurned(card, after), null);
        await LaidOut();
        Check(ZoneDesync.Describe(view, after) is null, ZoneDesync.Describe(view, after) ?? "");
        Same(size, view.Size, "size");
        Near(size.X, size.Y, "square");
    }

    // A preview replaces the card shown and leaves the zone alone; Resync ends it
    [TestCase]
    public async Task Previews()
    {
        var c = NewCards(2);
        c[1].FaceDown();
        var zone = Zone(c[0]);
        var view = await View(zone);
        view.Preview(c[1]);
        Shows(view, c[1]);
        Check(view.FindCardNode(c[1])!.IsFront, "the placed card is face down");
        Check(ReferenceEquals(c[0], zone.Card), "the zone changed");
        view.Resync();
        Shows(view, c[0]);
    }

    // A tap reports the card, or the zone itself when it's empty
    [TestCase]
    public async Task ReportsTaps()
    {
        var card = NewCards(1)[0];
        var view = await View(Zone(card));
        List<CardBase?> clicked = [];
        view.Clicked += (_, tapped) => clicked.Add(tapped);
        await Tap(view.GetGlobalRect().GetCenter());
        view.Apply(new ZoneCardsLeft([ card ], null, Of(null)), null);
        await Tap(view.GetGlobalRect().GetCenter());
        Check(clicked.Count == 2 && ReferenceEquals(card, clicked[0]) && clicked[1] is null, $"{clicked.Count} click(s) reported");
    }

    // A long press reports the card
    [TestCase]
    public async Task ReportsLongPresses()
    {
        var card = NewCards(1)[0];
        var view = await View(Zone(card));
        List<CardBase?> held = [];
        view.LongPressed += (_, pressed) => held.Add(pressed);
        await Tap(view.GetGlobalRect().GetCenter(), heldFor: 0.8f);
        Check(held.Count == 1 && ReferenceEquals(card, held[0]), $"{held.Count} long press(es)");
    }

    // A drag aims only while aims are asked for
    [TestCase]
    public async Task Aims()
    {
        var view = await View(Zone(NewCards(1)[0]));
        List<AimStep> steps = [];
        view.Aiming += (_, step, _) => steps.Add(step);
        var from = view.GetGlobalRect().GetCenter();
        await Drag(from, from + new Vector2(300, 200));
        Same(0, steps.Count, "steps before aiming is on");
        view.SetGestures(swipes: false, aims: true);
        await Drag(from, from + new Vector2(300, 200));
        Check(steps.Count >= 2 && steps[0] == AimStep.Start && steps[^1] == AimStep.End, $"reported {string.Join(", ", steps)}");
    }

    // A card it may give is dragged onto a slot that takes it
    [TestCase]
    public async Task MovesByDrag()
    {
        var card = NewCards(1)[0];
        var from = await View(Zone(card));
        var to = await View(Zone());
        to.Position = new(400, 300);
        await LaidOut();
        List<CardBase> dropped = [];
        to.CardDropped += (_, taken, _, _) => dropped.Add(taken);
        to.OfferDrop(new((_, _) => [ new DropChoice("Place") ]));
        from.SetDraggable(_ => true);
        await Drag(from.GetGlobalRect().GetCenter(), to.GetGlobalRect().GetCenter());
        Check(dropped.Count == 1 && ReferenceEquals(card, dropped[0]), $"{dropped.Count} drop(s)");
    }

    // The highlight outlines the card only when it's allowed, and goes away
    [TestCase]
    public async Task Highlights()
    {
        var card = NewCards(1)[0];
        var view = await View(Zone(card));
        view.SetHighlight(true, _ => true);
        Check(view.GetNode<ReferenceRect>("Highlight").Visible && view.FindCardNode(card)!.Outline is not null, "it isn't highlighted");
        view.SetHighlight(false, null);
        Check(!view.GetNode<ReferenceRect>("Highlight").Visible && view.FindCardNode(card)!.Outline is null, "it's still highlighted");
    }

    // Targeted: a block over a plain slot
    [TestCase]
    public async Task ShowsTargetBlock()
    {
        var view = await View(Zone());
        view.SetTargeted(true);
        Check(view.GetNode<ColorRect>("Target").Visible, "no block is shown");
        view.SetTargeted(false);
        Check(!view.GetNode<ColorRect>("Target").Visible, "the block stays");
    }

    // Targeted: a unit circle has its own marks, and no block
    [TestCase]
    public async Task ShowsItsOwnTargetMark()
    {
        var view = await View(Zone(), UnitCircle);
        var mark = view.GetNode<Control>("%TargetMark");
        Check(!mark.Visible, "the arrows show from the start");
        view.SetTargeted(true);
        Check(mark.Visible && !view.HasNode("Target"), "the arrows don't show, or a block does");
        view.SetTargeted(false);
        Check(!mark.Visible, "the arrows stay");
    }

    // A unit circle's art shows what it's given, and its icon turns on the far side
    [TestCase]
    public async Task DrawsTheCircle()
    {
        var view = await View(Zone(), UnitCircle);
        var art = view.GetNode<UnitCircleArt>("Art");
        art.CircleColor = Colors.Red;
        art.FlippedAppearance = true;
        Same(Colors.Red, art.GetNode<TextureRect>("%CircleTexture").Modulate, "the circle's colour");
        var icon = art.GetNode<TextureRect>("%IconTexture");
        Check(icon.FlipH && icon.FlipV, "the icon isn't turned");
        Same(view.Size, art.Size, "the art's size");
    }
}
