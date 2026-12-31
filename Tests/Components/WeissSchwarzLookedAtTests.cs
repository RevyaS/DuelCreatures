using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.WeissSchwarz.Bots;
using GdUnit4;
using Godot;
using static ArC.CardGames.WeissSchwarz.WeissSchwarzCardFactory;

/// <summary>Weiss Schwarz skills about the top of the deck, on the real board: the cards seen wait for Confirm, and a card goes to the top or the waiting room by a button.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class WeissSchwarzLookedAtTests : ComponentTestBase
{
    const int MostFrames = 3000;

    [Before]
    public void Hurry() => Engine.TimeScale = 4;

    [After]
    public void StopHurrying() => Engine.TimeScale = 1;

    sealed record Table(WeissSchwarzInputProvider Provider, WeissSchwarzPlayArea You, Task Phase);

    // Your main phase at level 3 with stock to pay, playing this card from your hand onto the stage
    private async Task<Table> Play(WeissSchwarzCharacterCard card, WeissSchwarzCard? inClock = null)
    {
        Stage.Size = new(1080, 2160);
        var provider = GD.Load<PackedScene>("res://Games/WeissSchwarz/Board/WeissSchwarzInputProvider.tscn").Instantiate<WeissSchwarzInputProvider>();
        Stage.AddChild(provider);
        provider.Size = Stage.Size;
        var session = new WeissSchwarzSessionBuilder()
            .Player1(BrownDust2TrialDeckBot.Profile(), _ => provider)
            .Player2(BrownDust2TrialDeckBot.Profile(), services => new BrownDust2TrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        provider.SetEventBus(session.EventBus);
        // The board exists once StartGame returns; it's done once the starting player is decided
        var start = session.StartGame();
        provider.Show(session, BoardSleeves.Defaults<WeissSchwarzCard>());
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
        foreach(var other in you.Hand.Cards.ToList()) await editor.Remove(other);
        await editor.Put(card, you.Hand);
        // Level 3, with the card's color
        for(int i = 0; i < 3; i++) await editor.Put(BrownDust2.KnightOfBloodJustia with { }, you.Level);
        for(int i = 0; i < 3; i++) await editor.Put(you.Deck.Cards.First(), you.Stock);
        if(inClock is not null) await editor.Put(inClock, you.Clock);
        while(session.CurrentPhase is not WeissSchwarzMainPhase || !session.IsPlayerTurn(session.Game.Player1)) session.NextPhase();
        await LaidOut();
        var table = new Table(provider, you, session.ExecutePhase());
        await Until(table.Phase, () => provider.InputBoard.Button(BoardButton.NextPhase).Available, "a play can be made");
        await LaidOut();
        var node = provider.Board.GetNode("%PlayerHand").Descendants<Card>().Single(shown => shown.CurrentCard.IsSame(card));
        var stage = (Control)provider.InputBoard.ViewOf(you.CenterMiddle);
        await Drag(node.GetGlobalTransform() * (node.Size * new Vector2(0.5f, 0.3f)), stage.GetGlobalTransform() * (stage.Size / 2));
        return table;
    }

    private async Task UseSkill(Table table)
    {
        var picker = table.Provider.GetNode<SwipeUpPicker>("%SwipeUp");
        await Until(table.Phase, () => picker.Visible, "the skill is offered");
        await LaidOut();
        var skill = picker.GetNode<SelectionGrid>("%Row").Items[0].GetGlobalRect().GetCenter();
        await Drag(skill, new(skill.X, Stage.Size.Y * 0.15f));
    }

    [TestCase(Timeout = 60000)]
    public async Task TheTopCardsWaitForConfirm()
    {
        var table = await Play(BrownDust2.DimensionWitchEclipse);
        var top = table.You.Deck.Cards.Reverse().Take(2).ToList();
        var panel = table.Provider.GetNode<LookedAtPanel>("%LookedAt");
        var confirm = panel.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");
        // Its two skills trigger together
        var picker = table.Provider.GetNode<SwipeUpPicker>("%SwipeUp");
        for(int i = 0; i < 3 && !panel.Visible; i++)
        {
            await Until(table.Phase, () => panel.Visible || picker.Visible, "a skill or the cards show");
            if(!panel.Visible) await UseSkill(table);
            await Until(table.Phase, () => panel.Visible || picker.Visible, "the next one shows");
        }
        SameCards(top, panel.GetNode<SelectionGrid>("%Cards").Items.Select(item => item.Card), "the cards seen");
        await Until(table.Phase, () => !confirm.Disabled, "Confirm works");
        await Seconds(4);
        Check(panel.Visible, "the panel closed without Confirm");
        await Tap(confirm.GetGlobalRect().GetCenter());
        await Until(table.Phase, () => table.Provider.GetNode<CardArrangeView>("%CardArrange").Visible, "the order is asked");
        Check(!panel.Visible, "the panel is still up");
    }

    [TestCase(Timeout = 60000)]
    public async Task JustiaPutsACardOnTopOfTheDeck() => await JustiaHeals(toDeck: true);

    [TestCase(Timeout = 60000)]
    public async Task JustiaPutsACardIntoTheWaitingRoom() => await JustiaHeals(toDeck: false);

    private async Task JustiaHeals(bool toDeck)
    {
        var healed = BrownDust2.ThornOfTheDesertRubia with { };
        var table = await Play(BrownDust2.KnightOfBloodJustia with { }, healed);
        await UseSkill(table);
        var select = table.Provider.GetNode<CardSelectView>("%CardSelect");
        await Until(table.Phase, () => select.Visible, "the card to heal is asked");
        await LaidOut();
        await Tap(select.GetNode<SelectionGrid>("%Grid").Items.Single(item => item.Card.IsSame(healed)).GetGlobalRect().GetCenter());
        await Tap(select.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok").GetGlobalRect().GetCenter());

        var prompt = table.Provider.GetNode<CardPromptView>("%CardPrompt");
        await Until(table.Phase, () => prompt.Visible, "where it goes is asked");
        await LaidOut();
        var buttons = prompt.GetNode<PromptButtons>("%Buttons");
        var (ok, cancel) = (buttons.GetNode<Button>("%Ok"), buttons.GetNode<Button>("%Cancel"));
        Same("Top of the deck | Waiting room", $"{ok.Text} | {cancel.Text}", "the answers");
        await Tap((toDeck ? ok : cancel).GetGlobalRect().GetCenter());
        await Until(table.Phase, () => !table.You.Clock.Cards.ContainsSame(healed), "it leaves the clock");
        Check(toDeck ? table.You.Deck.Cards[^1].IsSame(healed) : table.You.WaitingRoom.Cards.ContainsSame(healed), "it isn't where it was put");
    }

    private async Task Until(Task game, Func<bool> done, string what)
    {
        for(int i = 0; i < MostFrames && !done(); i++)
        {
            if(game.IsFaulted) await game;
            await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check(done(), $"waited too long until {what} (screen up: {InputView.Current?.Name})");
    }
}
