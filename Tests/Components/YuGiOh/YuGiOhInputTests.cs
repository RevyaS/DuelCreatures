using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;
using GdUnit4;
using Godot;
using static ArC.CardGames.YuGiOh.Cards.YuGiOhCardsFactory;

namespace ComponentTests.YuGiOh;

/// <summary>YuGiOh played by touch against a bot, on the real board: summons from the Extra Deck's and the Graveyard's lists to their zones.</summary>
[TestSuite]
[TestCategory("SharedInput")]
[RequireGodotRuntime]
public sealed class YuGiOhInputTests : ComponentTestBase
{
    const int MostFrames = 900;

    [Before]
    public void Hurry() => Engine.TimeScale = 4;

    [After]
    public void StopHurrying() => Engine.TimeScale = 1;

    sealed record Table(YuGiOhInputProvider Provider, YuGiOhGameSession Session, YuGiOhPlayArea You, Task Phase);

    private Task<Table> MainPhase(params YuGiOhMonsterCard[] monsters) => MainPhase(monsters, buried: null);

    // Your first Main Phase, with these monsters face up on your field and one in your Graveyard
    private async Task<Table> MainPhase(YuGiOhMonsterCard[] monsters, YuGiOhMonsterCard? buried)
    {
        Stage.Size = new(1080, 2160);
        var provider = GD.Load<PackedScene>("res://Games/YuGiOh/Board/YuGiOhInputProvider.tscn").Instantiate<YuGiOhInputProvider>();
        Stage.AddChild(provider);
        provider.Size = Stage.Size;
        var session = new YuGiOhSessionBuilder()
            .Player1(PulseOfTheKingStructureDeckBot.Profile(), _ => provider)
            .Player2(PulseOfTheKingStructureDeckBot.Profile(), services => new PulseOfTheKingStructureDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        provider.SetEventBus(session.EventBus);
        // The board exists once StartGame returns; it's done once the starting player is decided
        var start = session.StartGame();
        provider.Show(session, BoardSleeves.Defaults<YuGiOhCard>());
        // The player chooses when they won the coin flip
        var intro = provider.GetNode<TurnOrderIntro>("%TurnOrderIntro");
        (intro.OutcomeTime, intro.HoldTime, intro.FadeTime) = (0.1f, 0.1f, 0.1f);
        var goFirst = intro.GetNode<Button>("%GoFirst");
        var started = provider.ShowTurnOrder(start);
        await Until(started, () => started.IsCompleted || goFirst.IsVisibleInTree(), "the coin lands");
        if(!started.IsCompleted) goFirst.EmitSignal(BaseButton.SignalName.Pressed);
        await Until(started, () => started.IsCompleted, "the game starts");

        var you = session.Game.Board.Player1Area;
        var editor = new BoardEditor(session.Game.Board);
        foreach(var (monster, zone) in monsters.Zip(you.ControlledMonsterZones)) await editor.Put(monster, zone);
        if(buried is not null) await editor.Put(buried, you.Graveyard);
        while(session.CurrentPhase is not YuGiOhMainPhase || !session.IsPlayerTurn(session.Game.Player1)) session.NextPhase();
        await LaidOut();
        return new(provider, session, you, session.ExecutePhase());
    }

    [TestCase(Timeout = 60000)]
    public async Task ASynchroSummon_ItsMaterialsAddUpToItsLevel()
    {
        var (tuner, level3, level4, level2Tuner) = (Resonators.DarkResonator, Kings.MagicalKingMoonstar, Generic.BoneArchfiend, Resonators.VisionResonator);
        var table = await MainPhase(tuner, level3, level4, level2Tuner);
        var (provider, you) = (table.Provider, table.You);
        List<SfxCue> sounds = [];
        provider.Board.Sfx.CuePlayed += (cue, _) => sounds.Add(cue);
        var dragon = you.ExtraMonsterDeck.Cards.Single(card => card.Name == RedDragonArchfiends.RedRisingDragon.Name);

        // The Extra Deck's list, the monster, Synchro Summon in its details
        await Until(table.Phase, () => provider.Board.Descendants<BoardButtonView>().Any(button => button.IsVisibleInTree() && !button.Disabled), "an action is asked for");
        var pile = provider.Board.GetNode("%Player1Area").GetNode<Control>("%ExtraMonsterDeck");
        await Tap((pile.GetGlobalTransform() * (pile.Size / 2)).Clamp(new(12, 12), Stage.Size - new Vector2(12, 12)));
        await LaidOut();
        var listed = provider.Descendants<CardList>().Single(list => list.IsVisibleInTree()).Descendants<Card>().First(node => node.CurrentCard.IsSame(dragon));
        await Tap(listed.GetGlobalTransform() * (listed.Size / 2));
        await LaidOut();
        var commands = provider.Descendants<CardCommandsPart>().Single(part => part.IsVisibleInTree()).Descendants<Button>().Where(button => button.Visible).ToList();
        Same("Synchro Summon", string.Join(", ", commands.Select(button => button.Text)), "what the monster can do");
        await Tap(commands[0].GetGlobalRect().GetCenter());

        // Its materials: OK only once the Levels are 6
        var fieldSelect = provider.GetNode<FieldSelectView>("%FieldSelect");
        var ok = fieldSelect.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");
        await Until(table.Phase, () => fieldSelect.Visible, "the materials are asked");
        await TapZoneOf(tuner);
        Check(ok.Disabled, "a Tuner alone is enough");
        await TapZoneOf(level4);
        Check(ok.Disabled, "3 + 4 is enough for a Level 6");
        await TapZoneOf(level4);
        await TapZoneOf(level3);
        Check(!ok.Disabled, "3 + 3 isn't enough for a Level 6");
        ok.EmitSignal(BaseButton.SignalName.Pressed);

        // Its zone, then its position
        await Until(table.Phase, () => you.Graveyard.Contains(tuner) && fieldSelect.Visible, "the zone is asked");
        await TapZone(you.MonsterZones.First(zone => zone.Card is null));
        var choice = provider.Descendants<CardChoicePanel>().Single();
        await Until(table.Phase, () => choice.Visible, "the position is asked");
        await LaidOut();
        await Tap(choice.Descendants<Card>().First(node => node.IsVisibleInTree()).GetGlobalRect().GetCenter());
        await Until(table.Phase, () => you.ControlledMonsterZones.Any(zone => zone.Card.IsSame(dragon)) && sounds.Contains(YuGiOhSfx.SynchroSummon), "the monster lands");

        SameCards([ tuner, level3 ], you.Graveyard.Cards.OrderBy(card => card.IsSame(tuner) ? 0 : 1).ToList(), "the materials in the Graveyard");
        Check(sounds.IndexOf(YuGiOhSfx.Materials) is >= 0 and var materials && materials < sounds.IndexOf(YuGiOhSfx.SynchroSummon), $"the sounds: {string.Join(", ", sounds)}");

        Task TapZoneOf(CardBase card) => TapZone(you.MonsterZones.First(zone => zone.Card.IsSame(card)));

        async Task TapZone(MonsterZone zone)
        {
            var view = provider.Board.GetNode("%Player1Area").GetNode<Control>($"%MonsterZone{Array.IndexOf(you.MonsterZones, zone) + 1}");
            await Tap(view.GetGlobalTransform() * (view.Size / 2));
            await LaidOut();
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task AMonsterInTheGraveyard_IsSpecialSummonedItsOwnWay()
    {
        var (kiSikil, lilLa, twins) = (EvilTwins.EvilTwinKiSikil, EvilTwins.EvilTwinLilLa, EvilTwins.EvilTwinsKiSikilAndLilLa);
        var table = await MainPhase([ kiSikil, lilLa ], twins);
        var (provider, you) = (table.Provider, table.You);

        await Until(table.Phase, () => provider.Board.Descendants<BoardButtonView>().Any(button => button.IsVisibleInTree() && !button.Disabled), "an action is asked for");
        var pile = provider.Board.GetNode("%Player1Area").GetNode<Control>("%Graveyard");
        Check(pile.GetNode<ReferenceRect>("Highlight").Visible, "the Graveyard isn't marked");
        await Tap((pile.GetGlobalTransform() * (pile.Size / 2)).Clamp(new(12, 12), Stage.Size - new Vector2(12, 12)));
        await LaidOut();
        await Tap(provider.CardListComponent.ShownCards.Single(node => node.CurrentCard.IsSame(twins)).GetGlobalRect().GetCenter());
        await Seconds(1);
        var details = provider.CardDetails.Details;
        // Its own way is the row after its effects, maybe further down the scroll
        var summon = details.Descendants<SkillListPart>().Single(part => part.IsVisibleInTree()).GetNode("%Rows").GetChildren().OfType<Control>().Last();
        details.Descendants<ScrollContainer>().Single(scroll => scroll.IsAncestorOf(summon)).EnsureControlVisible(summon);
        await LaidOut();
        await Tap(summon.GetGlobalRect().GetCenter());
        var activate = details.GetNode<Button>("%Activate");
        Check(activate.IsVisibleInTree() && !activate.Disabled, "it can't be summoned from the Graveyard");
        activate.EmitSignal(BaseButton.SignalName.Pressed);

        // Its tributes, then its zone and position when they're asked
        var fieldSelect = provider.GetNode<FieldSelectView>("%FieldSelect");
        await Until(table.Phase, () => fieldSelect.Visible, "the tributes are asked");
        foreach(var tribute in new[] { kiSikil, lilLa }) await TapZone(you.MonsterZones.First(zone => zone.Card.IsSame(tribute)));
        fieldSelect.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok").EmitSignal(BaseButton.SignalName.Pressed);
        await Until(table.Phase, () => you.Graveyard.Contains(kiSikil) && fieldSelect.Visible, "the zone is asked");
        await TapZone(you.MonsterZone3);
        var choice = provider.Descendants<CardChoicePanel>().Single();
        await Until(table.Phase, () => choice.Visible, "the position is asked");
        await Tap(choice.Descendants<Card>().First(node => node.IsVisibleInTree()).GetGlobalRect().GetCenter());
        await Until(table.Phase, () => you.MonsterZone3.Card.IsSame(twins), "it's summoned");

        async Task TapZone(MonsterZone zone)
        {
            var view = provider.Board.GetNode("%Player1Area").GetNode<Control>($"%MonsterZone{Array.IndexOf(you.MonsterZones, zone) + 1}");
            await Tap(view.GetGlobalTransform() * (view.Size / 2));
            await LaidOut();
        }
    }

    // running: what's meant to get there; its failure is the test's
    private async Task Until(Task running, Func<bool> done, string what)
    {
        for(int i = 0; i < MostFrames; i++)
        {
            if(running.IsFaulted) await running;
            if(done())
            {
                await LaidOut();
                return;
            }
            await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check(false, $"waited too long until {what}");
    }
}
