using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using GdUnit4;
using Godot;
using static ComponentTestBase;

namespace ComponentTests.Gacha;

/// <summary>Every game's gacha: what its boxes hold, and its packs opening on the debug scene.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class GachaTests : ComponentTestBase
{
    const int BoxesRolled = 200;

    private PlayerGacha Gacha => DataManager.Get(Stage).Gacha;
    private IEnumerable<GachaSet> SetsOf(GachaGame game) => Gacha.SetFilesOf(game).Select(file => file.Set!);

    [TestCase]
    public void EverySetIsUsable()
    {
        foreach(var game in GachaGames.All)
        {
            Check(Gacha.SetFilesOf(game).Count > 0, $"{game.Name} has no set");
            // Vanguard's against ArC's cards: the generated card pool may be older than a set
            var cards = game.Cards(DataManager.Get(Stage).Decks);
            var problems = GachaSetValidator.ValidateAll(Gacha.SetFilesOf(game), id => game == GachaGames.Vanguard ? CardRegistry.Game.Contains(id) : cards.Contains(id), _ => true);
            Check(problems.Count == 0, string.Join("\n", problems.Select(file => $"{file.Key}: {string.Join(" | ", file.Value)}")));
        }
    }

    [TestCase]
    public void EveryBoxKeepsItsGuarantees()
    {
        var random = new Random(1);
        foreach(var set in GachaGames.All.SelectMany(SetsOf))
        {
            for(int i = 0; i < BoxesRolled; i++)
            {
                var box = GachaService.CreateBox(set, random);
                Same(set.PacksPerBox, box.Packs.Count, $"packs in a box of {set.Id}");
                Check(box.Packs.All(pack => pack.Cards.Count == set.CardsPerPack), $"a pack of {set.Id} has another number of cards");
                foreach(var (rarity, packs) in set.BoxHits)
                {
                    int found = box.Packs.Count(pack => pack.Cards[^1].RarityId == rarity);
                    Check(found >= packs, $"a box of {set.Id} has {found} {rarity}, not {packs}");
                }
            }
        }
    }

    [TestCase]
    public void FeaturedCardsComeMoreOften()
    {
        var set = SetsOf(GachaGames.Hololive).Single();
        var featured = set.Featured.Single(card => set.Cards[card] == GachaGames.Hololive.Highest.Id);
        var random = new Random(1);
        var hits = Enumerable.Range(0, 2000).Select(_ => GachaService.CreatePack(set, GachaGames.Hololive.Highest, random).Cards[^1].CardId).ToList();
        // Half of the time, and its share of the other half
        double expected = set.FeaturedChance + (1 - set.FeaturedChance) / set.GetCards(GachaGames.Hololive.Highest).Count;
        Near((float)expected, hits.Count(card => card == featured) / 2000f, "how often the featured Oshi comes", within: 0.05f);
    }

    [TestCase]
    public void EachGameKeepsItsOwnCardsAndBoxes()
    {
        var sets = GachaGames.All.SelectMany(SetsOf).ToList();
        Same(sets.Count, sets.Select(set => set.Id).Distinct().Count(), "ids of sets, which a profile keeps its boxes under");

        var profile = new Profile();
        foreach(var game in GachaGames.All)
        {
            var set = SetsOf(game).First();
            GachaService.ResetBox(profile, set, new Random(1));
            profile.Resources.Tickets = set.TicketCost;
            int before = profile.CardCount;
            var cards = GachaService.OpenPack(profile, set, 0).Cards;
            int kept = cards.Count(card => card.DustedCopies == 0);
            Same(kept, game.OwnedIn(profile).Values.Sum(), $"{game.Name} cards kept");
            Same(before + kept, profile.CardCount, "cards of every game");
        }
        Same(GachaGames.All.Count - 1, profile.GameCards.Count, "games kept apart from Vanguard");
    }

    [TestCase]
    public async Task TheScreenShowsItsGamesSets()
    {
        foreach(var game in GachaGames.All)
        {
            var screen = GD.Load<PackedScene>("res://Screens/Gacha/Gacha.tscn").Instantiate<GachaScreen>();
            screen.Initialize(game);
            Stage.AddChild(screen);
            await LaidOut();
            Check(screen.GetNode<Label>("%Title").Text.Contains(game.Name), $"the title doesn't say {game.Name}");
            var buttons = screen.GetNode("%SetList").GetChildren().OfType<Button>().ToList();
            Same(SetsOf(game).Count(), buttons.Count, $"{game.Name} sets listed");
            // Vanguard's can't be opened while the generated card pool is older than the set
            if(game != GachaGames.Vanguard) Check(buttons.All(button => !button.Disabled), $"a set of {game.Name} can't be opened");
            screen.Free();
        }
    }

    [TestCase]
    public async Task TheMainScreenOpensTheTabItsGivenAndOffersItsGacha()
    {
        var data = DataManager.Get(Stage);
        foreach(DeckGame game in new DeckGame[] { data.Decks.Vanguard, data.Decks.YuGiOh, data.Decks.Hololive, data.Decks.WeissSchwarz, data.Decks.OnePiece })
        {
            var screen = GD.Load<PackedScene>("res://Screens/MainScreen.tscn").Instantiate<MainScreen>();
            screen.Initialize(game);
            Stage.AddChild(screen);
            await LaidOut();
            Check(((GameTab)screen.GetNode<TabContainer>("%TabContainer").GetCurrentTabControl()).DeckGame == game, $"{game.Format.Name}'s tab isn't open");
            Same(game != data.Decks.OnePiece, data.Gacha.Of(game) is not null, $"{game.Format.Name} has a gacha");
            screen.Free();
        }
    }

    [TestCase]
    public void OnlyTheLastPackHasTheBoxsPrize()
    {
        var set = SetsOf(GachaGames.WeissSchwarz).Single();
        var profile = new Profile();
        GachaService.ResetBox(profile, set, new Random(1));
        for(int i = 0; i < set.PacksPerBox; i++)
        {
            profile.Resources.Tickets = set.TicketCost;
            var cards = GachaService.OpenPack(profile, set, i).Cards;
            bool last = i == set.PacksPerBox - 1;
            Same(last, cards[^1].IsBoxPrize, $"pack {i + 1} ends with the prize");
            Same(set.CardsPerPack + (last ? 1 : 0), cards.Count, $"cards in pack {i + 1}");
        }
    }

    [TestCase("Vanguard", Timeout = 60000)]
    [TestCase("YuGiOh", Timeout = 60000)]
    [TestCase("Hololive", Timeout = 60000)]
    [TestCase("Weiss Schwarz", Timeout = 60000)]
    public async Task TheHitOpensInItsPlace(string name)
    {
        var debug = GD.Load<PackedScene>("res://DebugBoardRunner/GachaDebug.tscn").Instantiate<GachaDebug>();
        Stage.AddChild(debug);
        debug.Size = new(1080, 2160);
        await LaidOut();
        var game = GachaGames.All.Single(each => each.Name == name);
        Engine.TimeScale = 4;
        try
        {
            var result = debug.Open(game, game.Highest);
            var opening = debug.Opening!;
            bool dealt = false;
            opening.Dealt += () => dealt = true;
            var hint = opening.GetNode<Label>("%TapHint");
            await Until(() => hint.Visible, "the pack asks to be opened");
            await Tap(new(540, 1900));
            await Until(() => dealt, "the cards are dealt");

            var slots = opening.GetNode("%Stage").GetChildren().OfType<GachaCardSlot>().ToList();
            Same(result.Cards.Count, slots.Count, "cards dealt");
            Check(slots.All(slot => !StatsShown(slot)), "a card face down shows its stats");
            var hit = slots[^1];
            var stage = new Rect2(Vector2.Zero, debug.Size);
            float farthest = 0;
            opening.RevealAll();
            // Its place among the cards: under the ones after it. It's elsewhere only while it opens
            int place = hit.GetIndex();
            await Until(() =>
            {
                if(slots.All(slot => slot.Revealed) && hit.GetParent() == slots[0].GetParent() && hit.View.FaceUp) return true;
                farthest = Mathf.Max(farthest, hit.Position.DistanceTo(hit.RestPosition));
                // It's only big once it landed
                if(hit.Scale.X > 1.6f) Check(stage.Encloses(new Rect2(hit.Position + hit.Size / 2, Vector2.Zero).Grow(hit.Size.X * 0.8f)), "the hit is cut off by the screen's edge");
                return false;
            }, "every card is up");

            Check(slots.All(slot => slot.View.FaceUp), "a card is still face down");
            // Not every card has stats (e.g. a Hololive support), but each is its game's card, which puts on it what it has
            Check(slots.All(slot => slot.View.CardNode!.GetType() != typeof(Card)), "a card turned up shows only its art");
            Check(slots.Any(StatsShown), "no card turned up shows its stats");
            Check(farthest < hit.Size.X, $"the hit went {farthest} from its place");
            Near(0, hit.Position.DistanceTo(hit.RestPosition), "the hit is back in its place");
            Same(place, hit.GetIndex(), "the hit's place among the cards");

            var results = opening.GetNode<Control>("%Results");
            await Until(() => results.Visible, "the cards are arranged");
            var ordered = slots.OrderByDescending(slot => slot.PackCard.Rarity.Tier).ToList();
            var places = ordered.Select(slot => slot.View.GetGlobalRect()).ToList();
            var room = new Rect2(Vector2.Zero, new(debug.Size.X, results.GlobalPosition.Y));
            for(int i = 0; i < places.Count; i++)
            {
                Check(room.Encloses(places[i]), $"card {i + 1} is off the screen or under the results");
                if(i == 0) continue;
                Check(places[i].Position.Y > places[i - 1].Position.Y + 1 || places[i].Position.X > places[i - 1].Position.X, $"card {i + 1} comes before card {i}");
                Check(places.Take(i).All(other => !other.Intersects(places[i])), $"card {i + 1} covers another");
            }

            // Looked at one by one: a tap on a card, then the next with a swipe, closed by a tap
            var view = opening.GetNode<PulledCardView>("%CardView");
            var big = view.GetNode<TappableCard>("%Card");
            await Tap(places[1].GetCenter());
            Check(view.Visible, "a tap on a card shows it big");
            Check(big.Card.IsSame(ordered[1].View.Card), "it's the card tapped");
            Check(big.CardNode!.GetType() == ordered[1].View.CardNode!.GetType(), "the big card shows only its art");
            var middle = big.GetGlobalRect().GetCenter();
            await Drag(middle + new Vector2(150, 0), middle - new Vector2(150, 0));
            Check(big.Card.IsSame(ordered[2].View.Card), "a swipe shows the next card");
            await Tap(big.GetGlobalRect().GetCenter());
            Check(!view.Visible, "a tap closes it");
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }

    // Any of the texts and icons its game puts on a card
    private static bool StatsShown(GachaCardSlot slot) => slot.View.CardNode!.Descendants<ICardFacePart>().Any(part => part.IsStat && ((CanvasItem)part).IsVisibleInTree());

    private async Task Until(Func<bool> holds, string what)
    {
        // Counted in the scene's time, so it waits as long however fast the scene plays
        for(double waited = 0; waited < 40; waited += Stage.GetProcessDeltaTime())
        {
            if(holds()) return;
            await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check(false, $"it never happened that {what}");
    }
}
