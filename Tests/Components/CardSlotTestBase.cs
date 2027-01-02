using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

/// <summary>What the tests of slots share: a slot showing a zone, in the shared scenes or a game's.</summary>
public abstract class CardSlotTestBase : ComponentTestBase
{
    protected const string Slot = "res://Games/Shared/Board/Zones/CardSlot.tscn";
    protected const string Box = "res://Games/Shared/Board/Zones/CardBox.tscn";

    protected Task<CardSlot> View(TestSlot? zone, string scene = Slot) => Put<CardSlot>(scene, 0, view =>
    {
        view.CardScale = CardScale;
        if(zone is not null) view.Ready += () => view.Bind(zone);
    });

    protected static TestSlot Zone(CardBase? card = null, Orientation orientation = Orientation.VERTICAL)
        => card is null ? new() : TestBoard.SlotOf(card, orientation);

    protected static ZoneSnapshot Of(CardBase? card, Orientation orientation = Orientation.VERTICAL, Facing facing = Facing.UP)
        => new(card is null ? [] : [ new(card, facing) ], orientation);

    /// <summary>A card turned sideways in a square <paramref name="scene"/> leaves the layout as it is.</summary>
    protected async Task RestsInASquare(string scene)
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
}
