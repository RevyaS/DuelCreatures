using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Decks;

/// <summary>The deck builder's rows of cards: they fill the height, scroll sideways, and tell flicks up and down.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class DeckCardStripTests : ComponentTestBase
{
    ScrollContainer scroll = null!;
    DeckCardStrip strip = null!;
    readonly List<string> heard = [];

    private async Task ShowStrip(int count, float height)
    {
        heard.Clear();
        scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.ShowNever, VerticalScrollMode = ScrollContainer.ScrollMode.Disabled };
        strip = new() { CardScale = CardScale, Separation = 10, Padding = 0, SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        strip.SwipedUp += id => heard.Add($"up {id}");
        strip.SwipedDown += id => heard.Add($"down {id}");
        strip.Pressed += id => heard.Add($"tap {id}");
        scroll.AddChild(strip);
        Stage.AddChild(scroll);
        scroll.Position = new(20, 20);
        scroll.Size = new(500, height);
        Show(count);
        await LaidOut();
    }

    private void Show(int count) => strip.Show(NewCards(count).Select((card, i) => new StripCard(i.ToString(), card, "x1")));

    private TappableCard Card(int i) => strip.GetChildren().OfType<TappableCard>().ElementAt(i);
    private Vector2 CenterOf(int i) => Card(i).GetGlobalRect().GetCenter();

    [TestCase]
    public async Task TheRowsFillTheHeight()
    {
        await ShowStrip(12, height: 420);
        Near(20, Card(0).GetGlobalRect().Position.Y, "the first row's top");
        Near(440, Card(1).GetGlobalRect().End.Y, "the second row's bottom");
        Check(Card(2).GlobalPosition.X > Card(0).GlobalPosition.X, "the third card isn't in the next column");
        Check(strip.Size.X > scroll.Size.X, "there is nothing to scroll");
    }

    [TestCase]
    public async Task FlicksUpAndDownAreHeardAndSidewaysMovesScroll()
    {
        await ShowStrip(12, height: 420);
        await Drag(CenterOf(0), CenterOf(0) + new Vector2(5, -90));
        await Drag(CenterOf(2), CenterOf(2) + new Vector2(5, 90));
        await Tap(CenterOf(0));
        Same("up 0, down 2, tap 0", string.Join(", ", heard), "what was heard");
        Same(0, scroll.ScrollHorizontal, "scrolled by flicks");

        heard.Clear();
        await Drag(CenterOf(4), CenterOf(4) + new Vector2(-120, 10));
        Same(0, heard.Count, "gestures heard while scrolling");
        Check(scroll.ScrollHorizontal > 50, $"a sideways move scrolled {scroll.ScrollHorizontal}");
    }

    [TestCase]
    public async Task ShowingAgainKeepsTheCardsStillThere()
    {
        await ShowStrip(6, height: 200);
        var kept = Card(1);
        Show(3);
        await LaidOut();
        Same(3, strip.GetChildren().OfType<TappableCard>().Count(), "cards shown");
        Check(ReferenceEquals(kept, Card(1)), "a card still in the list was made again");
    }
}
