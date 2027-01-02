using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;
using GdUnit4;
using Godot;
using static ArC.CardGames.YuGiOh.Cards.YuGiOhCardsFactory;

namespace ComponentTests.YuGiOh;

/// <summary>YuGiOh's chain numbers on the board, over each link's card wherever it is, and the negated effects in a card's details.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class YuGiOhChainTests : ComponentTestBase
{
    const int MostPhases = 400;

    [Before]
    public void Hurry() => Engine.TimeScale = 20;

    [After]
    public void StopHurrying() => Engine.TimeScale = 1;

    private async Task<(YuGiOhInputProvider Provider, YuGiOhGameSession Session)> Game()
    {
        Stage.Size = new(1080, 2160);
        var session = new YuGiOhSessionBuilder()
            .Player1(PulseOfTheKingStructureDeckBot.Profile(), services => new PulseOfTheKingStructureDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
            .Player2(PulseOfTheKingStructureDeckBot.Profile(), services => new PulseOfTheKingStructureDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        await session.StartGame();
        var provider = GD.Load<PackedScene>("res://Games/YuGiOh/Board/YuGiOhInputProvider.tscn").Instantiate<YuGiOhInputProvider>();
        Stage.AddChild(provider);
        provider.Size = Stage.Size;
        provider.Show(session, BoardSleeves.Defaults<YuGiOhCard>());
        await LaidOut();
        return (provider, session);
    }

    private static string Numbers(ChainBadgeLayer layer) => string.Join(", ", layer.Shown.Select(badge => badge.Number).Order());

    [TestCase(Timeout = 60000)]
    public async Task EachCardShowsItsNumber_AndTheGraveyardItsHighest()
    {
        var (provider, session) = await Game();
        var you = session.Game.Board.Player1Area;
        var editor = new BoardEditor(session.Game.Board);
        var (onField, buried, buriedLater) = (Resonators.DarkResonator, Generic.BoneArchfiend, Kings.MagicalKingMoonstar);
        await editor.Put(onField, you.MonsterZone1);
        await editor.Put(buried, you.Graveyard);
        await editor.Put(buriedLater, you.Graveyard);
        await provider.Presenter.WhenIdle();

        var layer = provider.GetNode<ChainBadgeLayer>("%ChainBadges");
        List<ShownChainLink> links = [ new(onField, 1), new(buriedLater, 3), new(buried, 7) ];
        var zone = provider.Board.GetNode("%Player1Area").GetNode<CardSlot>("%MonsterZone1");
        layer.Follow(() => links, zone.DependOn<ArcDriver>());
        await LaidOut();

        Same("1, 7", Numbers(layer), "the numbers");
        var card = zone.FindCardNode(onField)!;
        var center = card.GetGlobalTransform() * (card.Size / 2);
        Check(layer.Shown.Single(badge => badge.Number == 1).Center.DistanceTo(center) < 2, "1 isn't over its card");
        foreach(var badge in layer.GetChildren().Cast<Control>().Where(badge => badge.Visible))
        {
            Check(layer.GetGlobalRect().Grow(1).Encloses(badge.GetGlobalRect()), $"{badge.Name} goes past the screen: {badge.GetGlobalRect()}");
        }

        // The highest one resolved
        links.RemoveAt(2);
        await LaidOut();
        Same("1, 3", Numbers(layer), "the numbers left");
        links.Clear();
        await LaidOut();
        Same("", Numbers(layer), "the numbers once the chain resolved");
    }

    [TestCase(Timeout = 90000)]
    public async Task InAGame_ALinkHasItsNumberFromItsActivationUntilItResolves()
    {
        var (provider, session) = await Game();
        var context = provider.Board.GetNode("%Player1Area").DependOn<ArcDriver>().ContextFor(BoardSide.Both);
        var (rising, longest) = (0, 0);
        List<string> wrong = [];
        bool Shows(CardBase card, int number) => provider.Board.ShownChain.Any(link => link.Number == number && link.Card.IsSame(card));
        // After the board's own steps for the same event
        session.EventBus.Subscribe<ChainLinkAddedEvent>(added =>
        {
            var (card, number) = (added.Link.Activation.Card, added.Link.Number);
            longest = Mathf.Max(longest, number);
            context.Present(() => { if(!Shows(card, number)) wrong.Add($"{card.Name} isn't link {number}"); });
        });
        session.EventBus.Subscribe<ChainLinkResolvedEvent>(resolved =>
        {
            var (card, number) = (resolved.Link.Activation.Card, resolved.Link.Number);
            context.Present(() => { if(Shows(card, number)) wrong.Add($"{card.Name} is still link {number}"); });
        });
        // The number is there while the card is held up
        provider.Board.Sfx.CuePlayed += (cue, _) => { if(cue == YuGiOhSfx.Activation && provider.Board.ShownChain.Count > 0) rising++; };

        for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++)
        {
            await session.ExecutePhase();
            await provider.Presenter.WhenIdle();
            if(provider.Board.ShownChain.Count > 0) wrong.Add($"{provider.Board.ShownChain.Count} links left after a phase");
        }

        Same("", string.Join("; ", wrong.Take(5)), "wrong numbers");
        Check(longest > 0, "no chain in the whole game");
        Check(rising > 0, "no card had its number while it rose");
    }

    [TestCase(Timeout = 60000)]
    public async Task TheDetailsSayWhenEffectsAreNegated()
    {
        var (provider, session) = await Game();
        var you = session.Game.Board.Player1Area;
        var monster = Resonators.DarkResonator;
        await new BoardEditor(session.Game.Board).Put(monster, you.MonsterZone1);
        await provider.Presenter.WhenIdle();
        var details = provider.GetNode("%CardDetails").Descendants<YuGiOhCardDetails>().Single();
        var negated = details.GetNode<Control>("%Negated");

        details.Show(new CardDetail(monster, you.MonsterZone1, []));
        Check(!negated.Visible, "negated before anything negates it");

        await session.Actions.Do(YuGiOhRestrictions.NegateEffects(session.Game.Player2, monster) with { By = Origin.Game });
        details.Show(new CardDetail(monster, you.MonsterZone1, []));
        Check(negated.Visible, "not shown as negated");
        Check(details.GetNode<Label>("%NegatedBy").Text.Contains(monster.Name.ToString()), $"it says \"{details.GetNode<Label>("%NegatedBy").Text}\"");
        // Also from a prompt, which doesn't say where the card is
        details.Show(new CardDetail(monster));
        Check(negated.Visible, "not shown as negated from a prompt");
    }
}
