using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.OnePiece;
using ArC.CardGames.OnePiece.Bots;
using ArC.CardGames.Premade;
using ArC.CardGames.Setup;
using ArC.CardGames.Rules;
using GdUnit4;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;
using static ArC.CardGames.OnePiece.OnePieceCardFactory;

namespace ComponentTests.OnePiece;

/// <summary>
/// One Piece played by touch against a bot, on the real board: DON!! picked up along a drag and given together, an attack on
/// one Character of the row, a Character played onto a full row (and taken back), and the answers to an attack: a block,
/// counters, a life card's trigger; and what else is asked: given DON!! to return, the redraw.
/// </summary>
[TestSuite]
[TestCategory("SharedInput")]
[RequireGodotRuntime]
public sealed class OnePieceInputTests : ComponentTestBase
{
    const int MostFrames = 900;

    [Before]
    public void Hurry() => Engine.TimeScale = 4;

    [After]
    public void StopHurrying() => Engine.TimeScale = 1;

    sealed record Table(OnePieceInputProvider Provider, OnePieceGameSession Session, OnePiecePlayArea You, OnePiecePlayArea Opponent, Task Phase)
    {
        public Vector2 At(CardBase card)
        {
            var node = Provider.Board.Descendants<ZoneView>().Select(view => view.FindCardNode(card)).First(found => found is not null)!;
            return node.GetGlobalTransform() * (node.Size / 2);
        }

        public Vector2 Middle(string zone)
        {
            var view = Provider.Board.GetNode("%Player1Area").GetNode<Control>($"%{zone}");
            return view.GetGlobalTransform() * (view.Size / 2);
        }
    }

    // A main phase of yours, or the opponent's, with these cards on the board
    private async Task<Table> MainPhase(bool yours, OnePieceCard[] hand, OnePieceCharacterCard[] characters, int don,
        OnePieceCharacterCard[] theirs, OnePieceCard? topOfLife = null, OnePieceCharacterCard? rested = null, bool starts = true)
    {
        Stage.Size = new(1080, 2160);
        var provider = GD.Load<PackedScene>("res://Games/OnePiece/Board/OnePieceInputProvider.tscn").Instantiate<OnePieceInputProvider>();
        Stage.AddChild(provider);
        provider.Size = Stage.Size;
        var session = new OnePieceSessionBuilder()
            .Player1(BonneyStarterDeckBot.Profile(), _ => provider)
            .Player2(YamatoStarterDeckBot.Profile(), services => new YamatoStarterDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        provider.SetEventBus(session.EventBus);
        // The board exists once StartGame returns; it's done once the starting player is decided
        var start = session.StartGame();
        provider.Show(session, BoardSleeves.Defaults<OnePieceCard>());
        // The player chooses when they won the coin flip
        var intro = provider.GetNode<TurnOrderIntro>("%TurnOrderIntro");
        (intro.OutcomeTime, intro.HoldTime, intro.FadeTime) = (0.1f, 0.1f, 0.1f);
        var goFirst = intro.GetNode<Button>("%GoFirst");
        var started = provider.ShowTurnOrder(start);
        await Until(started, () => started.IsCompleted || goFirst.IsVisibleInTree(), "the coin lands");
        if(!started.IsCompleted) goFirst.EmitSignal(BaseButton.SignalName.Pressed);
        await Until(started, () => started.IsCompleted, "the game starts");

        var (you, opponent) = (session.Game.Board.Player1Area, session.Game.Board.Player2Area);
        var editor = new BoardEditor(session.Game.Board);
        await editor.Put(hand, you.Hand);
        await editor.Put(characters, you.CharacterArea);
        await editor.Put(theirs, opponent.CharacterArea);
        for(int i = 0; i < don; i++) await editor.Put(Dons.Common, you.DonArea);
        foreach(var area in new[] { you, opponent })
        {
            for(int i = 0; i < 3; i++) await editor.Put(area.Deck.Cards.First(), area.Life);
        }
        if(topOfLife is not null) await editor.Put(topOfLife, you.Life);
        // Nobody attacks on their first turn
        while(session.TurnCount < 3 || session.CurrentPhase is not OnePieceMainPhase || session.IsPlayerTurn(session.Game.Player1) != yours) session.NextPhase();
        foreach(var card in you.DonArea.Cards.ToList()) await editor.Turn(card, Orientation.VERTICAL);
        // The phase that turns the Leaders up was skipped
        foreach(var area in new[] { you, opponent }) await editor.Turn(area.Leader.Card!, Facing.UP);
        if(rested is not null) await editor.Turn(rested, Orientation.HORIZONTAL);
        await LaidOut();
        return new(provider, session, you, opponent, starts ? session.ExecutePhase() : Task.CompletedTask);
    }

    [TestCase(Timeout = 60000)]
    public async Task DonPickedUpAlongADragIsGivenTogether()
    {
        var zoro = Characters.Zoro.Zoro_OP07_034;
        var table = await MainPhase(yours: true, [], [ zoro ], don: 4, []);
        await Asked(table);
        var don = table.You.DonArea.Cards.ToList();
        // Straight up from the third, clear of the fourth
        await DragAlong(table.At(don[0]), table.At(don[1]), table.At(don[2]), new(table.At(don[2]).X, table.At(zoro).Y), table.At(zoro));
        await Until(table.Phase, () => table.You.CharacterArea.InPlayOf(zoro).Attached(OnePieceAttachments.Dons).Count == 3, "the three DON!! are given");
        await Asked(table);
        Same(1, table.You.DonArea.Count, "DON!! left");
        Check(!Shown(table, table.You.DonArea.Cards).CurrentlyDragged, "the DON!! that stayed doesn't show");
    }

    [TestCase(Timeout = 60000)]
    public async Task ADragAimsAtOneCharacter()
    {
        var urouge = Characters.Urouge.Urouge_OP07_021;
        var (rested, active) = (Characters.Raizo.Raizo_OP06_112, Characters.Kawamatsu.Kawamatsu_OP06_103);
        var table = await MainPhase(yours: true, [], [ urouge ], don: 0, [ rested, active ], rested: rested);
        List<AttackRequest> attacks = [];
        table.Session.EventBus.Subscribe<AttackRequest>(attacks.Add);
        await Asked(table);

        await Drag(table.At(urouge), table.At(active));
        await LaidOut();
        Same(0, attacks.Count, "attacks on an active Character");
        await Drag(table.At(urouge), table.At(rested));
        await Until(table.Phase, () => attacks.Count == 1, "the rested Character is attacked");
        Check(attacks[0].UnitTargets.Single().Card.IsSame(rested), "another card was attacked");
    }

    [TestCase(Timeout = 60000)]
    public async Task AFullRowAsksWhoLeavesAndCanBeTakenBack()
    {
        var zoro = Characters.Zoro.Zoro_OP07_034;
        OnePieceCharacterCard[] row = [ Characters.Urouge.Urouge_OP07_021, Characters.Caribou.Caribou_OP07_023, Characters.Coribou.Coribou_OP07_025,
            Characters.Bartolomeo.Bartolomeo_OP07_031, Characters.Luffy.Luffy_OP07_033 ];
        var table = await MainPhase(yours: true, [ zoro ], row, don: 2, []);
        var fieldSelect = table.Provider.GetNode<FieldSelectView>("%FieldSelect");

        await Asked(table);
        await Drag(table.At(zoro), table.Middle("CharacterArea"));
        await Until(table.Phase, () => fieldSelect.Visible, "who leaves is asked");
        await LaidOut();
        Press(fieldSelect, "%Cancel");
        await Until(table.Phase, () => !fieldSelect.Visible, "the play is taken back");
        await Asked(table);
        Check(table.You.Hand.Cards.ContainsSame(zoro) && !Shown(table, [ zoro ]).CurrentlyDragged, "the card isn't back in the hand");
        Same(2, table.You.DonArea.VerticalCards.Count(), "active DON!! once taken back");

        await Drag(table.At(zoro), table.Middle("CharacterArea"));
        await Until(table.Phase, () => fieldSelect.Visible, "who leaves is asked again");
        await LaidOut();
        await Tap(table.At(row[2]));
        await Until(table.Phase, () => table.You.CharacterArea.Cards.ContainsSame(zoro), "the Character is played");
        Check(table.You.Trash.Cards.ContainsSame(row[2]), "the picked Character didn't leave");
    }

    [TestCase(Timeout = 60000)]
    public async Task ABlockerTakesTheAttack()
    {
        var blocker = Characters.Urouge.Urouge_OP07_021;
        var table = await MainPhase(yours: false, [], [ blocker ], don: 0, [ Characters.KouzukiMomonosuke.KouzukiMomonosuke_ST28_004 ]);
        List<BlockRequest> blocks = [];
        table.Session.EventBus.Subscribe<BlockRequest>(blocks.Add);
        var fieldSelect = table.Provider.GetNode<FieldSelectView>("%FieldSelect");
        await Until(table.Phase, () => fieldSelect.Visible, "the block is asked for");
        await LaidOut();
        Same("No Block", fieldSelect.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Cancel").Text, "the button to not block");
        await Tap(table.At(blocker));
        await Until(table.Phase, () => blocks.Count == 1, "the Character blocks");
        Check(blocks[0].Blocker.Card.IsSame(blocker), "another card blocks");
    }

    [TestCase(Timeout = 60000)]
    public async Task PickedCountersAreAddedOneByOne()
    {
        OnePieceCard[] hand = [ Characters.ScratchmenApoo.ScratchmenApoo_EB01_015, Characters.BasilHawkins.BasilHawkins_ST24_003, Characters.Coribou.Coribou_OP07_025 ];
        var table = await MainPhase(yours: false, hand, [], don: 0, [ Characters.KouzukiMomonosuke.KouzukiMomonosuke_ST28_004 ]);
        List<CounterRequest> counters = [];
        table.Session.EventBus.Subscribe<CounterRequest>(counters.Add);
        var view = table.Provider.GetNode<OnePieceCounterView>("%CounterView");
        await Until(table.Phase, () => view.Visible, "the counter screen opens");
        await LaidOut();
        // The rest of the hand has no counter
        SameCards(hand[..2], view.GetNode<SelectionGrid>("%Grid").Items.Select(item => item.Card), "cards offered");
        var before = int.Parse(view.GetNode<Label>("%AttackedPower").Text);
        foreach(var item in view.GetNode<SelectionGrid>("%Grid").Items.ToList()) await Tap(item.GetGlobalRect().GetCenter());
        Same(before + 4000, int.Parse(view.GetNode<Label>("%AttackedPower").Text), "power with both counters");
        PressOk(view);
        await Until(table.Phase, () => counters.Count == 2, "both counters are used");
        SameCards(hand[..2], counters.Select(counter => counter.Card), "counters used");
    }

    [TestCase(Timeout = 60000)]
    public async Task ATriggerIsAskedOnceTheLifeCardIsTaken()
    {
        var life = Characters.Raizo.Raizo_OP06_112;
        var table = await MainPhase(yours: false, [], [], don: 0, [ Characters.KouzukiMomonosuke.KouzukiMomonosuke_ST28_004 ], life);
        var prompt = table.Provider.GetNode<CardPromptView>("%CardPrompt");
        await Until(table.Phase, () => prompt.Visible, "the trigger is asked");
        await LaidOut();
        Same("Activate", prompt.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok").Text, "the button to use it");
        Press(prompt, "%Cancel");
        await Until(table.Phase, () => table.You.Hand.Cards.ContainsSame(life), "the card goes to the hand");
    }

    [TestCase(Timeout = 60000)]
    public async Task EachTapReturnsOneGivenDon()
    {
        var (zoro, urouge) = (Characters.Zoro.Zoro_OP07_034, Characters.Urouge.Urouge_OP07_021);
        var table = await MainPhase(yours: true, [], [ zoro, urouge ], don: 4, [], starts: false);
        foreach(var unit in new[] { zoro, zoro, urouge, urouge })
            await table.Session.Actions.Do(new AttachDonRequest(table.Session.Game.Player1, table.You.InPlay(unit)));
        CardBase[] GivenTo(CardBase card) => [ ..table.You.InPlay(card).Attached(OnePieceAttachments.Dons).Cards ];
        var (onZoro, onUrouge) = (GivenTo(zoro), GivenTo(urouge));

        var answer = ((IPlayerInput)table.Provider).Choose(
            new Choosing<CardBase>([ ..onZoro, ..onUrouge ], Quantity.Exactly(2), "Return 2 given DON!!", OnePieceCosts.ReturnGivenDon(2)));
        var fieldSelect = table.Provider.GetNode<FieldSelectView>("%FieldSelect");
        await Until(answer, () => fieldSelect.Visible, "which DON!! are asked");
        await LaidOut();
        await Tap(table.At(zoro));
        await Tap(table.At(urouge));
        PressOk(fieldSelect);
        await Until(answer, () => answer.IsCompleted, "the DON!! are picked");
        SameCards([ onZoro[0], onUrouge[0] ], await answer, "DON!! returned");
    }

    [TestCase(Timeout = 60000)]
    public async Task TheHandIsShownToRedrawOrKeep()
    {
        OnePieceCard[] hand = [ Characters.Zoro.Zoro_OP07_034, Characters.Urouge.Urouge_OP07_021 ];
        var table = await MainPhase(yours: true, hand, [], don: 0, [], starts: false);
        var answer = ((IPlayerInput)table.Provider).Confirm(new Confirmation("Redraw your hand?", new RedrawHandQuestion()));
        var prompt = table.Provider.GetNode<CardPromptView>("%CardPrompt");
        await Until(answer, () => prompt.Visible, "the redraw is asked");
        var buttons = prompt.GetNode<PromptButtons>("%Buttons");
        Check(buttons.GetNode<Button>("%Ok").Text == "Redraw" && buttons.GetNode<Button>("%Cancel").Text == "Keep", "the buttons aren't Redraw | Keep");
        PressOk(prompt);
        await Until(answer, () => answer.IsCompleted, "the redraw is answered");
        Check(await answer, "Redraw didn't redraw");
    }

    private static Card Shown(Table table, IReadOnlyList<CardBase> cards)
        => table.Provider.Board.Descendants<ZoneView>().Select(view => view.FindCardNode(cards[0])).First(node => node is not null)!;

    // Your next action is asked for: only then does End Turn show
    private Task Asked(Table table) => Until(table.Phase, () => table.Provider.Board.Descendants<BoardButtonView>().Single().IsVisibleInTree(), "an action is asked for");

    private static void PressOk(InputView view) => Press(view, "%Ok");
    private static void Press(InputView view, string button)
        => view.GetNode<PromptButtons>("%Buttons").GetNode<Button>(button).EmitSignal(BaseButton.SignalName.Pressed);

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
