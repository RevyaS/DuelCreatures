using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Hololive;
using ArC.CardGames.YuGiOh;
using GdUnit4;
using Godot;

namespace ComponentTests.Decks;

/// <summary>The deck builder shows one of a game's decks at a time.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class DeckBuilderScreenTests : ComponentTestBase
{
    private async Task<DeckBuilderScreen> Open(DeckGame game)
    {
        var screen = GD.Load<PackedScene>("res://Screens/DeckBuilder/DeckBuilderScreen.tscn").Instantiate<DeckBuilderScreen>();
        screen.Initialize(game, game.NewDecks().ElementAt(1).Create(), null);
        Stage.Size = new(1080, 2160);
        Stage.AddChild(screen);
        await LaidOut();
        return screen;
    }

    private static Button[] Tabs(Node screen) => screen.GetNode("%Sections").GetChildren().OfType<Button>().ToArray();

    [TestCase]
    public async Task ItStartsBelowTheCamera()
    {
        var screen = await Open(new YuGiOhDecks());
        var back = screen.GetNode<Control>("%BackButton");
        var (top, bottom) = (back.GetGlobalRect().Position.Y, screen.GetGlobalRect().End.Y);
        screen.Descendants<CameraInset>().Single().DesktopInset = 110;
        await LaidOut();
        Near(top + 110, back.GetGlobalRect().Position.Y, "top of the header");
        Near(bottom, screen.GetGlobalRect().End.Y, "bottom of the screen");
    }

    [TestCase]
    public async Task TheExtraDeckHasItsOwnTab()
    {
        var game = new YuGiOhDecks();
        var screen = await Open(game);
        var (deck, pool) = (screen.GetNode<DeckCardStrip>("%DeckCards"), screen.GetNode<DeckCardStrip>("%Pool"));
        Same(2, Tabs(screen).Length, "tabs");
        Check(deck.Ids.Concat(pool.Ids).All(id => game.CardOf(id) is not YuGiOhExtraDeckMonsterCard), "an Extra Deck monster is shown with the Main Deck");

        Tabs(screen)[1].EmitSignal(BaseButton.SignalName.Pressed);
        Check(deck.Ids.Count > 0 && pool.Ids.Count > 0, "the Extra Deck's tab is empty");
        Check(deck.Ids.Concat(pool.Ids).All(id => game.CardOf(id) is YuGiOhExtraDeckMonsterCard), "a Main Deck card is shown with the Extra Deck");
    }

    [TestCase]
    public async Task ACardToPickFromShowsTheCopiesLeft()
    {
        var screen = await Open(new YuGiOhDecks());
        var (deck, pool) = (screen.GetNode<DeckCardStrip>("%DeckCards"), screen.GetNode<DeckCardStrip>("%Pool"));
        var place = pool.Ids.ToList().FindIndex(id => !deck.Ids.Contains(id));
        var (id, card) = (pool.Ids[place], pool.GetChildren().OfType<TappableCard>().ElementAt(place));
        pool.GetParent<ScrollContainer>().EnsureControlVisible(card);
        await LaidOut();
        Same("x3", card.BadgeText, "the tag of a card not in the deck");

        var center = card.GetGlobalRect().GetCenter();
        await Drag(center, center - new Vector2(0, 150));
        Check(deck.Ids.Contains(id), "swiping it up didn't put it in the deck");
        Same("x2", card.BadgeText, "its tag with one in the deck");
        await Drag(center, center + new Vector2(0, 150));
        Same("x3", card.BadgeText, "its tag once that is taken out");
    }

    [TestCase]
    public async Task TheDetailsAndTheBigArtStepThroughTheCardsShown()
    {
        var game = new YuGiOhDecks();
        var screen = await Open(game);
        var pool = screen.GetNode<DeckCardStrip>("%Pool");
        // Few enough to reach the end, and not in the order of all cards
        screen.GetNode<Button>("%FilterButton").EmitSignal(BaseButton.SignalName.Pressed);
        Option(screen, "Lv1").ButtonPressed = true;
        screen.GetNode<Control>("%FilterSheet").Hide();
        await LaidOut();
        Check(pool.Ids.Count > 2, "too few cards to step through");

        var view = screen.GetNode<DeckCardView>("%CardView");
        var (card, art) = (view.GetNode<TappableCard>("%Card"), view.GetNode<CardArtView>("%ArtView"));
        var big = art.GetNode<TappableCard>("%Art");
        void Shows(TappableCard on, int place, string what) => Same(game.CardOf(pool.Ids[place]).Name.ToString(), on.Card.Name.ToString(), what);

        await Tap(pool.GetChildren().OfType<TappableCard>().Single(shown => shown.Card.Name == game.CardOf(pool.Ids[0]).Name).GetGlobalRect().GetCenter());
        Shows(card, 0, "the card tapped");
        Check(view.GetNode<Button>("%PreviousButton").Disabled, "the first card has one before it");
        await Tap(view.GetNode<Control>("%NextButton").GetGlobalRect().GetCenter());
        Shows(card, 1, "the card after pressing beside it");

        await Tap(card.GetGlobalRect().GetCenter());
        Check(art.Visible && big.Size.X > card.Size.X * 1.2f, "tapping the card doesn't show its art big");
        Shows(big, 1, "the art");
        foreach(var shown in new[] { card, big })
            Check(shown.CardNode!.GetNode<Control>("%Front").GetGlobalRect().IsEqualApprox(shown.CardNode.GetGlobalRect()), "a border shows around the art");
        Check(screen.GetGlobalRect().Encloses(art.GetNode<Control>("%NextButton").GetGlobalRect()), "the arrow is off the screen");
        // Anywhere at the side, not only on the arrow
        await Tap(art.GetNode<Control>("%NextButton").GetGlobalRect().Position + new Vector2(20, 300));
        Shows(big, 2, "the art after pressing the side");
        await Tap(art.GetNode<Control>("%PreviousButton").GetGlobalRect().GetCenter());
        Shows(big, 1, "the art after going back");
        var center = big.GetGlobalRect().GetCenter();
        await Drag(center, center - new Vector2(200, 0));
        Shows(big, 2, "the art after a swipe");
        for(var i = 2; i < pool.Ids.Count - 1; i++) await Tap(art.GetNode<Control>("%NextButton").GetGlobalRect().GetCenter());
        Shows(big, pool.Ids.Count - 1, "the last art");
        Check(art.GetNode<Button>("%NextButton").Disabled, "the last card has one after it");

        screen.GetNode<Button>("%BackButton").EmitSignal(BaseButton.SignalName.Pressed);
        Check(!art.Visible && view.Visible, "going back closes more than the art");
        Shows(card, pool.Ids.Count - 1, "the details after the art is closed");
        await Tap(card.GetGlobalRect().GetCenter());
        await Tap(center);
        Check(!art.Visible && view.Visible, "a tap doesn't close only the art");
    }

    [TestCase]
    public async Task FiltersShowAnyOfOneGroupAndAllOfDifferentOnes()
    {
        var game = new YuGiOhDecks();
        var screen = await Open(game);
        var (pool, button) = (screen.GetNode<DeckCardStrip>("%Pool"), screen.GetNode<Button>("%FilterButton"));
        var everything = pool.Ids.Count;
        button.EmitSignal(BaseButton.SignalName.Pressed);

        Option(screen, "Lv4").ButtonPressed = true;
        Option(screen, "Lv1").ButtonPressed = true;
        Check(pool.Ids.Any() && pool.Ids.All(id => game.CardOf(id) is YuGiOhNormalMonsterCard { Level: 1 or 4 }), "Lv4 and Lv1 don't show just those");
        Same(2, pool.Ids.Select(id => ((YuGiOhNormalMonsterCard)game.CardOf(id)).Level).Distinct().Count(), "levels shown");

        Option(screen, "Machine").ButtonPressed = true;
        Check(pool.Ids.Any() && pool.Ids.All(id => game.CardOf(id) is YuGiOhNormalMonsterCard { Level: 1 or 4 } monster && monster.Types.Contains(MonsterType.MACHINE)),
            "a type doesn't narrow the levels down");

        // The Extra Deck starts unfiltered, with its own values
        Tabs(screen)[1].EmitSignal(BaseButton.SignalName.Pressed);
        Same("Filter", button.Text, "the filter button");
        button.EmitSignal(BaseButton.SignalName.Pressed);
        Option(screen, "Cyberse").ButtonPressed = true;
        Check(pool.Ids.Any() && pool.Ids.All(id => ((YuGiOhMonsterCard)game.CardOf(id)).Types.Contains(MonsterType.CYBERSE)), "Cyberse shows others");

        screen.GetNode<Button>("%FilterSheet/%ClearButton").EmitSignal(BaseButton.SignalName.Pressed);
        Tabs(screen)[0].EmitSignal(BaseButton.SignalName.Pressed);
        Same(everything, pool.Ids.Count, "cards after clearing");
    }

    [TestCase]
    public async Task TypingLeavesTheFiltersWithThatText()
    {
        var game = new HololiveDecks();
        var screen = await Open(game);
        var (pool, search) = (screen.GetNode<DeckCardStrip>("%Pool"), screen.GetNode<LineEdit>("%FilterSheet/%SearchBar"));
        screen.GetNode<Button>("%FilterButton").EmitSignal(BaseButton.SignalName.Pressed);
        await LaidOut();
        var everything = Options(screen).Length;

        // Without its space, and in other capitals
        search.GrabFocus();
        search.Text = "todorokihaj";
        search.EmitSignal(LineEdit.SignalName.TextChanged, search.Text);
        await LaidOut();
        Same("Todoroki Hajime", string.Join(", ", Options(screen)), "filters found");

        await Tap(Option(screen, "Todoroki Hajime").GetGlobalRect().GetCenter());
        Check(pool.Ids.Any() && pool.Ids.All(id => game.CardOf(id) is HololiveUnitCard { Member: HololiveMember.TODOROKI_HAJIME }), "the member's filter isn't on");
        Check(search.HasFocus(), "picking a filter closed the keyboard");

        // What was picked stays so when the list changes
        search.Text = "";
        search.EmitSignal(LineEdit.SignalName.TextChanged, search.Text);
        Check(Option(screen, "Todoroki Hajime").ButtonPressed, "the picked filter isn't shown so");
        Check(Options(screen).Length >= everything, "clearing the search doesn't bring the filters back");
    }

    [TestCase]
    public async Task ALongGroupShowsTheRestWhenAsked()
    {
        var sheet = GD.Load<PackedScene>("res://Screens/DeckBuilder/DeckFilterSheet.tscn").Instantiate<DeckFilterSheet>();
        Stage.Size = new(1080, 2160);
        Stage.AddChild(sheet);
        var filter = new DeckFilter("Archetype", _ => []);
        // The last one is picked, so it shows too
        sheet.Show(Enumerable.Range(1, 40).Select(i => new FilterOption(filter, $"Archetype {i}", i == 40)), 0);
        await LaidOut();

        var shown = sheet.GetNode("%Groups").Descendants<Button>().ToArray();
        Same(sheet.MostShown + 2, shown.Length, "values shown, with the picked one and the button for the rest");
        await Tap(shown[^1].GetGlobalRect().GetCenter());
        Same(40, sheet.GetNode("%Groups").Descendants<Button>().Count(), "values shown when asked");
    }

    private static string[] Options(Node screen) => screen.GetNode("%FilterSheet/%Groups").Descendants<Button>().Select(button => button.Text.Trim()).ToArray();

    private static Button Option(Node screen, string text) => screen.GetNode("%FilterSheet/%Groups").Descendants<Button>().First(button => button.Text.Trim() == text);

    [TestCase]
    public async Task DraggingTheChipsPicksNone()
    {
        var screen = await Open(new YuGiOhDecks());
        var chips = screen.GetNode("%Chips").GetChildren().OfType<Button>().ToArray();
        var shown = screen.GetNode<DeckCardStrip>("%Pool").Ids.Count;
        var from = chips[1].GetGlobalRect().GetCenter();
        await Drag(from, from + new Vector2(-40, 0));
        Check(chips[0].ButtonPressed && !chips[1].ButtonPressed, "a drag pressed the chip");
        Same(shown, screen.GetNode<DeckCardStrip>("%Pool").Ids.Count, "cards shown");

        await Tap(chips[1].GetGlobalRect().GetCenter());
        Check(!chips[0].ButtonPressed && chips[1].ButtonPressed, "a tap didn't");
    }

    [TestCase]
    public async Task TheCheersHaveTheirOwnTabWithoutChips()
    {
        var game = new HololiveDecks();
        var screen = await Open(game);
        var pool = screen.GetNode<DeckCardStrip>("%Pool");
        Check(pool.Ids.All(id => game.CardOf(id) is HololiveMemberCard or HololiveSupportCard), "an Oshi or a cheer is shown with the main deck");

        Tabs(screen)[1].EmitSignal(BaseButton.SignalName.Pressed);
        Check(pool.Ids.Count > 0 && pool.Ids.All(id => game.CardOf(id) is CheerCard), "the cheer deck's tab doesn't show the cheers");
        Check(!screen.GetNode<Control>("%ChipScroll").Visible, "chips for one kind of card");
    }
}
