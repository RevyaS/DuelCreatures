using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using GdUnit4;
using Godot;

namespace ComponentTests.Hud;

/// <summary>With card details open, one tap on another card shows that one's, a tap on nothing closes them, and cards can still be dragged.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class CardDetailsOverlayTests : ComponentTestBase
{
    static readonly Vector2 Nothing = new(700, 500);

    // Details at the right, over a screen of their own; the zones are put at the left
    private CardDetailsOverlay Overlay(float slideTime = 0)
    {
        var overlay = new CardDetailsOverlay { SlideTime = slideTime, Visible = false };
        overlay.AddChild(new CardDetailsView { Position = new(500, 40), Size = new(200, 300) });
        Stage.AddChild(overlay);
        overlay.Size = new(900, 700);
        return overlay;
    }

    // Two face-up cards on the board, looked at with overlay
    private async Task<(ZoneView View, List<CardBase> Cards)> Board(CardDetailsOverlay overlay)
    {
        var cards = NewCards(2);
        var zone = TestBoard.ZoneOf([ ..cards ]);
        var view = await Put<ZoneView>("res://Games/Shared/Board/Zones/ZoneView.tscn", 400, _ => {});
        var driver = new ArcDriver(new EventBus(), new Presenter(), new SfxBus());
        driver.Bind(view, zone, BoardSide.Player);
        var list = GD.Load<PackedScene>("res://Games/Shared/HUD/CardList.tscn").Instantiate<CardList>();
        list.Visible = false;
        Stage.AddChild(list);
        new CardInspector(list, overlay, new InputBoard(new ActivationGateSlot(), [])).Follow(driver);
        await LaidOut();
        return (view, cards);
    }

    private static Vector2 CenterOf(ZoneView view, CardBase card) => view.CardRect(card)!.Value.GetCenter();

    [TestCase]
    public async Task OnePressShowsAnotherCard()
    {
        var overlay = Overlay();
        var (view, cards) = await Board(overlay);
        var clicks = 0;
        await Tap(CenterOf(view, cards[0]));
        Check(cards[0].IsSame(overlay.Details.Current?.Card), "the first card's details don't show");
        view.Clicked += (_, _) => clicks++;
        await Tap(CenterOf(view, cards[1]));
        Check(overlay.Visible && cards[1].IsSame(overlay.Details.Current?.Card), "the second card's details don't show after one press");
        Same(0, clicks, "clicks that reached the board");
    }

    [TestCase]
    public async Task PressingNothingCloses()
    {
        var overlay = Overlay();
        var (view, cards) = await Board(overlay);
        await Tap(CenterOf(view, cards[0]));
        await Tap(Nothing);
        Check(!overlay.Visible, "the details stay open");
    }

    [TestCase]
    public async Task CardsCanBeDragged()
    {
        var overlay = Overlay();
        var (view, cards) = await Board(overlay);
        view.SetDraggable(_ => true);
        var area = new DropArea { Position = new(40, 450), Size = new(300, 200), MouseFilter = Control.MouseFilterEnum.Ignore };
        Stage.AddChild(area);
        List<CardBase?> dropped = [];
        area.CardDropped += node => dropped.Add(node.CurrentCard);
        var clicks = 0;
        await Tap(CenterOf(view, cards[0]));
        view.Clicked += (_, _) => clicks++;
        await Drag(CenterOf(view, cards[1]), area.GetGlobalRect().GetCenter());
        Same(1, dropped.Count, "cards dropped");
        Check(cards[1].IsSame(dropped[0]), "another card was dropped");
        Check(overlay.Visible && cards[0].IsSame(overlay.Details.Current?.Card), "the details don't stay as they were");
        // The overlay takes taps again
        await Tap(CenterOf(view, cards[1]));
        Same(0, clicks, "clicks that reached the board");
        Check(cards[1].IsSame(overlay.Details.Current?.Card), "a tap after the drag doesn't show the card");
    }

    [TestCase]
    public async Task SlidesInOnlyAsItOpens()
    {
        var overlay = Overlay(slideTime: 0.3f);
        var cards = NewCards(2);
        overlay.Show(new CardDetail(cards[0]));
        Check(overlay.Position.X < 0, "it doesn't start at the left");
        await Seconds(0.5f);
        Near(0, overlay.Position.X, "where it ends");
        overlay.Show(new CardDetail(cards[1]));
        Near(0, overlay.Position.X, "where another card's details start");
    }
}
