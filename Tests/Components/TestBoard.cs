using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Flow;

/// <summary>The board that has a test's zones, so ArC's <see cref="BoardEditor"/> can put cards in them: only ArC changes a zone.</summary>
public sealed record TestBoard(TestPlayArea Mine) : TwoPlayerBoard<TestPlayArea>(Mine, new(new(), new()))
{
    /// <summary>A zone holding <paramref name="cards"/>, the last on top, each turned as it is.</summary>
    public static TestZone ZoneOf(params CardBase[] cards)
    {
        var zone = new TestZone();
        foreach(var card in cards) Put(card, zone, new(new(), zone));
        return zone;
    }

    /// <summary>A space holding <paramref name="card"/>, turned as it is.</summary>
    public static TestSlot SlotOf(CardBase card, Orientation orientation = Orientation.VERTICAL)
    {
        var slot = new TestSlot();
        Put(card, slot.At(orientation), new(slot, new()));
        return slot;
    }

    /// <summary>Turns <paramref name="card"/> face down the way ArC allows: by placing it so.</summary>
    public static void TurnFaceDown(CardBase card)
    {
        var slot = new TestSlot();
        Edit(card, slot.At(Facing.DOWN), new(slot, new()));
    }

    private static void Put(CardBase card, ICardDestination<CardBase> to, TestPlayArea area) => Edit(card, to.At(card.Facing), area);

    // Nothing listens to this board, so the edit is done as it returns
    private static void Edit(CardBase card, ICardDestination<CardBase> to, TestPlayArea area)
        => new BoardEditor(new TestBoard(area)).Put(card, to).GetAwaiter().GetResult();
}

/// <summary>The zones of a <see cref="TestBoard"/>.</summary>
public sealed record TestPlayArea(TestSlot Slot, TestZone Zone) : PlayAreaBase(new EventBus());
