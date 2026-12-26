using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using static ComponentTestBase;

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
            var hit = slots[^1];
            var stage = new Rect2(Vector2.Zero, debug.Size);
            float farthest = 0;
            opening.RevealAll();
            await Until(() =>
            {
                farthest = Mathf.Max(farthest, hit.Position.DistanceTo(hit.RestPosition));
                // It's only big once it landed
                if(hit.Scale.X > 1.6f) Check(stage.Encloses(new Rect2(hit.Position + hit.Size / 2, Vector2.Zero).Grow(hit.Size.X * 0.8f)), "the hit is cut off by the screen's edge");
                return hint.Visible;
            }, "every card is up");

            Check(slots.All(slot => slot.View.FaceUp), "a card is still face down");
            Check(farthest < hit.Size.X, $"the hit went {farthest} from its place");
            Near(0, hit.Position.DistanceTo(hit.RestPosition), "the hit is back in its place");
            Same(slots.Count - 1, hit.GetIndex(), "the hit's place among the cards");

            await Tap(new(540, 1900));
            Check(opening.GetNode<Control>("%Results").Visible, "the results are shown");
            Same(result.Cards.Count, opening.GetNode("%ResultsList").GetChildCount(), "rows of results");
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }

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
