using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Premade;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;
using GdUnit4;
using Godot;

namespace ComponentTests.YuGiOh;

/// <summary>What YuGiOh sounds like: a game between bots plays its sounds as its events happen, each with its file.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class YuGiOhSoundsTests : ComponentTestBase
{
    const int MostPhases = 400;

    // Sounds without a file yet
    static readonly SfxCue[] Silent = [ YuGiOhSfx.Activation, YuGiOhSfx.Negated ];

    [TestCase]
    public void EverySoundHasItsFile()
    {
        foreach(var (cue, path) in new YuGiOhPresentation().SfxStreams.Where(stream => !Silent.Contains(stream.Key)))
        {
            Check(ResourceLoader.Exists(path), $"{cue.Name} has no file ({path})");
        }
    }

    [Before]
    public void Hurry() => Engine.TimeScale = 20;

    [After]
    public void StopHurrying() => Engine.TimeScale = 1;

    [TestCase(Timeout = 90000)]
    public async Task ASynchroDecksGameSoundsAsItHappens()
    {
        var synchros = 0;
        // One game may end without a Synchro Summon
        for(int game = 0; game < 5 && synchros == 0; game++)
        {
            var session = new YuGiOhSessionBuilder()
                .Player1(new(YuGiOhOpponents.DeckOf(YuGiOhOpponentType.PulseOfTheKingStructureDeckBot)), services => new PulseOfTheKingStructureDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
                .Player2(new(YuGiOhOpponents.DeckOf(YuGiOhOpponentType.PulseOfTheKingStructureDeckBot)), services => YuGiOhOpponents.Create(YuGiOhOpponentType.PulseOfTheKingStructureDeckBot, BotDifficulty.MASTER, services))
                .Build().Session;
            await session.StartGame();
            var provider = GD.Load<PackedScene>("res://Games/YuGiOh/Board/YuGiOhInputProvider.tscn").Instantiate<YuGiOhInputProvider>();
            Stage.AddChild(provider);
            provider.Show(session, BoardSleeves.Defaults<YuGiOhCard>());
            var (landings, paid, gathered) = (0, 0, 0);
            provider.Board.Sfx.CuePlayed += (cue, _) =>
            {
                if(cue == YuGiOhSfx.SynchroSummon) landings++;
                if(cue == YuGiOhSfx.Materials) gathered++;
            };
            session.EventBus.Subscribe<SynchroMaterialRequest>(_ => paid++);
            session.EventBus.Subscribe<PlayUnitRequest>(play => synchros += play.Mechanic is SynchroSummonMechanic ? 1 : 0);

            for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++)
            {
                await session.ExecutePhase();
                await provider.Presenter.WhenIdle();
            }

            Check(session.IsGameOver(), "the game didn't end");
            Same(synchros, landings, "times a Synchro Summon was heard");
            Same(paid, gathered, "times Synchro Materials were heard");
            provider.Free();
        }
        Check(synchros > 0, "no Synchro Summon in any of the games");
    }

    [TestCase(Timeout = 90000)]
    public async Task AGameSoundsAsItHappens()
    {
        var session = new YuGiOhSessionBuilder()
            .Player1(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services => new ExosisterTacticalTryDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
            .Player2(new(YuGiOhDeckFactory.ExosisterTacticalTryDeck), services => new ExosisterTacticalTryDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        await session.StartGame();
        var provider = GD.Load<PackedScene>("res://Games/YuGiOh/Board/YuGiOhInputProvider.tscn").Instantiate<YuGiOhInputProvider>();
        Stage.AddChild(provider);
        provider.Show(session, BoardSleeves.Defaults<YuGiOhCard>());

        Dictionary<SfxCue, int> heard = [], expected = [];
        List<SfxCue> summons = [];
        provider.Board.Sfx.CuePlayed += (cue, _) => 
        {
            heard[cue] = heard.GetValueOrDefault(cue) + 1;
            if(cue == YuGiOhSfx.Materials || cue == YuGiOhSfx.XyzSummon) summons.Add(cue);
        };
        void Expect(SfxCue cue) => expected[cue] = expected.GetValueOrDefault(cue) + 1;
        bool IsPlayers(PlayerProfile player) => ReferenceEquals(player, session.Game.Player1);
        session.EventBus.Subscribe<TurnStartedEvent>(started => Expect(IsPlayers(started.TurnPlayer) ? YuGiOhSfx.PlayerTurn : YuGiOhSfx.OpponentTurn));
        session.EventBus.Subscribe<PhaseStartedEvent>(started =>
        {
            if(started.Phase is not (ShufflePhase or DrawPhase)) Expect(IsPlayers(started.TurnPlayer) ? YuGiOhSfx.PlayerPhase : YuGiOhSfx.OpponentPhase);
        });

        foreach(var prompt in provider.Descendants<PromptButtons>().ToList())
        {
            prompt.GetNode<Button>("%Ok").EmitSignal(BaseButton.SignalName.Pressed);
            Expect(YuGiOhSfx.Decide);
            prompt.GetNode<Button>("%Cancel").EmitSignal(BaseButton.SignalName.Pressed);
            Expect(YuGiOhSfx.Cancel);
        }

        for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++)
        {
            await session.ExecutePhase();
            await provider.Presenter.WhenIdle();
        }

        Check(session.IsGameOver(), "the game didn't end");
        GD.Print("Heard: ", string.Join(", ", heard.OrderBy(cue => cue.Key.Name).Select(cue => $"{cue.Key.Name} {cue.Value}")));
        foreach(var (cue, times) in expected) Same(times, heard.GetValueOrDefault(cue), $"times {cue.Name} was heard");
        var xyz = session.History.All.Select(performed => performed.Request).OfType<PlayUnitRequest>().Count(play => play.Mechanic is XyzSummonMechanic);
        Check(xyz > 0, "no Xyz Summon in the whole game");
        Same(xyz, heard.GetValueOrDefault(YuGiOhSfx.XyzSummon), "times an Xyz Summon was heard");
        // Each one: its materials gather, then it lands (this deck has no Link Monster)
        for(var i = 0; i < summons.Count; i++) Same(i % 2 == 0 ? YuGiOhSfx.Materials : YuGiOhSfx.XyzSummon, summons[i], $"sound {i + 1} of the Xyz Summons");
        Same(xyz * 2, summons.Count, "sounds of the Xyz Summons");
    }
}
