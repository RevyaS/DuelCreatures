using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using GdUnit4;
using Godot;

/// <summary>The pile driven by an ArC zone. Changes are applied without animations.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class StackZoneTests : ComponentTestBase
{
    static readonly CardMove Move = new(nameof(StackZoneTests));

    private Task<StackZone> View(IEnumerable<CardBase> cards, Action<StackZone>? setUp = null)
        => Put<StackZone>("res://Games/Shared/Board/Zones/StackZone.tscn", 0, view =>
        {
            var zone = new TestZone();
            foreach(var card in cards) zone.AddCard(card);
            view.CardScale = CardScale;
            view.ShowCount = true;
            setUp?.Invoke(view);
            view.Ready += () => view.Bind(zone);
        });

    private static ZoneSnapshot Of(params CardBase[] cards) => new(cards.Select(card => new CardSnapshot(card, Facing.UP)).ToList(), null);

    private static void Shows(StackZone view, CardBase? top, int count)
    {
        SameCards(top is null ? [] : [ top ], view.Displayed.Cards.Select(card => card.Card), "on top");
        Same(count, view.CountValue, "count");
        Same(count.ToString(), view.GetNode<Label>("%CardCount").Text, "count shown");
    }

    // Binding shows the last card and how many there are
    [TestCase]
    public async Task BindingShowsTheTop()
    {
        var c = NewCards(3);
        var view = await View(c);
        Shows(view, c[2], 3);
        Check(ZoneDesync.Describe(view) is null, ZoneDesync.Describe(view) ?? "");
    }

    // An empty pile shows no card
    [TestCase]
    public async Task ShowsAnEmptyZone() => Shows(await View([]), null, 0);

    // Cards arrive on top and leave; the one under shows again
    [TestCase]
    public async Task FollowsTheZone()
    {
        var c = NewCards(3);
        var view = await View([ c[0] ]);
        view.Apply(new ZoneCardsArrived([ c[1], c[2] ], null, Move, Of([.. c])), null);
        Shows(view, c[2], 3);
        view.Apply(new ZoneCardsLeft([ c[2] ], null, Of(c[0], c[1])), null);
        Shows(view, c[1], 2);
        view.Apply(new ZoneCardsLeft([ c[0], c[1] ], null, Of()), null);
        Shows(view, null, 0);
    }

    // A shuffle changes the top card, not the count
    [TestCase]
    public async Task Shuffles()
    {
        var c = NewCards(2);
        var view = await View(c);
        view.Apply(new ZoneShuffled(Of(c[1], c[0])), null);
        Shows(view, c[0], 2);
    }

    // A hidden pile: the top shows its back, and that's no desync
    [TestCase]
    public async Task HiddenStaysHidden()
    {
        var c = NewCards(2);
        var view = await View(c, view => view.SetHidden(true));
        Check(view.Displayed.Top is { IsFaceUp: false }, "the top card is face up");
        view.Apply(new ZoneCardTurned(c[1], Of([.. c])), null);
        Check(view.Displayed.Top is { IsFaceUp: false }, "it was flipped up");
        Check(ZoneDesync.Describe(view, Of([.. c])) is null, "hidden cards count as a desync");
    }

    // AlwaysShowCards: the top shows its front, though the game hides it and it's face down
    [TestCase]
    public async Task AlwaysShowsCards()
    {
        var c = NewCards(1);
        await FaceDown(c[0]);
        var view = await View(c, view => view.SetHidden(true));
        view.AlwaysShowCards = true;
        Check(view.Displayed.Top is { IsFaceUp: true }, "the top card is face down");
        Check(ZoneDesync.Describe(view) is null, ZoneDesync.Describe(view) ?? "");
    }

    // The count only shows when asked for
    [TestCase]
    public async Task HidesTheCount()
    {
        var view = await View(NewCards(2), view => view.ShowCount = false);
        Check(!view.GetNode<Label>("%CardCount").Visible, "the count shows");
        Same(null, view.ShownTotal, "ShownTotal");
    }

    // A tap reports the top card, or the pile itself when it's empty
    [TestCase]
    public async Task ReportsTaps()
    {
        var c = NewCards(2);
        var view = await View(c);
        List<CardBase?> clicked = [];
        view.Clicked += (_, card) => clicked.Add(card);
        await Tap(view.GetGlobalRect().GetCenter());
        view.Apply(new ZoneCardsLeft(c, null, Of()), null);
        await Tap(view.GetGlobalRect().GetCenter());
        Check(clicked.Count == 2 && c[1].IsSame(clicked[0]) && clicked[1] is null, $"{clicked.Count} click(s) reported");
    }

    // Its sleeve goes on the top card, also a later one
    [TestCase]
    public async Task Sleeves()
    {
        var c = NewCards(2);
        var view = await View([ c[0] ]);
        var sleeve = new ColorSleeveInfo { Color = Colors.Red };
        view.UseSleeve(sleeve);
        view.Apply(new ZoneCardsArrived([ c[1] ], null, Move, Of([.. c])), null);
        Check(sleeve.IsSame(view.FindCardNode(c[1])!.SleeveInfo), "the new top card has another sleeve");
    }

    // Swipes, aims and dragging out are refused
    [TestCase]
    public async Task RefusesGestures()
    {
        var view = await View([]);
        view.SetGestures(false, false);
        view.SetDraggable(null);
        Fails<NotSupportedException>(() => view.SetGestures(true, false), "swipes");
        Fails<NotSupportedException>(() => view.SetGestures(false, true), "aims");
        Fails<NotSupportedException>(() => view.SetDraggable(_ => true), "dragging out");
    }
}
