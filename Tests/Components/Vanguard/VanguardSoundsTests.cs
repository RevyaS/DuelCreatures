using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Skills;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using Godot;

namespace ComponentTests.Vanguard;

/// <summary>What Vanguard sounds like: every sound has its file, and a game between bots plays them as its events happen.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardSoundsTests : ComponentTestBase
{
    const int MostPhases = 400;

    [TestCase]
    public void EverySoundHasItsFile()
    {
        var presentation = new VanguardPresentation();
        foreach(var (cue, path) in presentation.SfxStreams) Check(ResourceLoader.Exists(path), $"{cue.Name} has no file ({path})");
        foreach(var won in new[] { true, false }) Check(presentation.SfxStreams.ContainsKey(presentation.SoundOfResult(won)!.Value), $"no sound for a game {(won ? "won" : "lost")}");
    }

    [TestCase]
    public void NextPhaseSoundsInVanguardOnly()
    {
        Same(VanguardSfx.PhaseChangeButton, new VanguardPresentation().ButtonSounds[BoardButton.NextPhase], "Vanguard's Next Phase sound");
        Same(0, new DefaultPresentation().ButtonSounds.Count, "button sounds of a game without its own");
    }

    [TestCase(Timeout = 60000)]
    public async Task AGameSoundsAsItHappens()
    {
        Engine.TimeScale = 20;
        try
        {
            await PlayAGame();
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }

    private async Task PlayAGame()
    {
        var session = new VanguardSessionBuilder()
            .Player1(new(RoyalPaladinTrialDeckBot.Deck), services => new RoyalPaladinTrialDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
            .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        await session.StartGame();
        var provider = GD.Load<PackedScene>("res://Games/Vanguard/Board/VanguardInputProvider.tscn").Instantiate<VanguardInputProvider>();
        Stage.AddChild(provider);
        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());

        Dictionary<SfxCue, int> heard = [], expected = [];
        provider.Board.Sfx.CuePlayed += (cue, _) => heard[cue] = heard.GetValueOrDefault(cue) + 1;
        void Expect(SfxCue cue) => expected[cue] = expected.GetValueOrDefault(cue) + 1;
        session.EventBus.Subscribe<TurnStartedEvent>(_ => Expect(VanguardSfx.TurnChange));
        session.EventBus.Subscribe<CardsMovedEvent>(moved =>
        {
            if(moved.To is DamageZone) Expect(VanguardSfx.DamageTaken);
            if(moved is { From: DamageZone, To: DropZone }) Expect(VanguardSfx.DamageHealed);
            if(moved.Reason is CheckTopCardRequest) Expect(VanguardSfx.CardChecked);
            if(moved is { To: TriggerZone } && moved.Cards.Cast<VanguardCard>().Any(card => card.Trigger != VanguardTrigger.NONE)) Expect(VanguardSfx.TriggerRevealed);
            if(moved is { From: RearGuard, To: DropZone, Reason: HitRearGuardRequest }) Expect(VanguardSfx.Retired);
        });
        // The attacker's power and the attacked units' together, then each one hit
        session.EventBus.Subscribe<AttackRequest>(_ => Expect(VanguardSfx.PowerCount));
        session.EventBus.Subscribe<AttackHitEvent>(_ => Expect(VanguardSfx.PowerCount));
        session.EventBus.Subscribe<PhaseStartedEvent>(started => { if(started.Phase is VanguardAttackPhase) Expect(VanguardSfx.PhaseChange); });
        session.EventBus.Subscribe<AttackMissedEvent>(_ => Expect(VanguardSfx.AttackFailed));
        session.EventBus.Subscribe<SkillUseStartedEvent>(_ => Expect(VanguardSfx.SkillActivated));

        // Every prompt's OK and Cancel, on every screen
        var prompts = provider.Descendants<PromptButtons>().ToList();
        Check(prompts.Count > 0, "no prompts to press");
        foreach(var prompt in prompts)
        {
            prompt.GetNode<Button>("%Ok").EmitSignal(BaseButton.SignalName.Pressed);
            Expect(VanguardSfx.Select);
            prompt.GetNode<Button>("%Cancel").EmitSignal(BaseButton.SignalName.Pressed);
            Expect(VanguardSfx.Cancel);
        }

        for(int phase = 0; phase < MostPhases && !session.IsGameOver(); phase++)
        {
            await session.ExecutePhase();
            await provider.Presenter.WhenIdle();
        }

        Check(session.IsGameOver(), "the game didn't end");
        GD.Print("Heard: ", string.Join(", ", heard.OrderBy(cue => cue.Key.Name).Select(cue => $"{cue.Key.Name} {cue.Value}")));
        Check(expected.ContainsKey(VanguardSfx.DamageTaken) && expected.ContainsKey(VanguardSfx.TriggerRevealed), "no damage or trigger in the whole game");
        foreach(var (cue, times) in expected.Where(cue => cue.Key != VanguardSfx.Retired)) Same(times, heard.GetValueOrDefault(cue), $"times {cue.Name} was heard");
        Check(heard.GetValueOrDefault(VanguardSfx.Retired) >= expected.GetValueOrDefault(VanguardSfx.Retired), "a retired rear-guard wasn't heard");
        foreach(var cue in heard.Keys) Check(PresentationConfig.SfxStreams.ContainsKey(cue), $"{cue.Name} is played but has no file");
    }
}
