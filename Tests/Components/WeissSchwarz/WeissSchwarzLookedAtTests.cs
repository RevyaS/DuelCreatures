using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Premade;
using ArC.CardGames.Rules;
using ArC.CardGames.Skills;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.WeissSchwarz.Bots;
using Origin = ArC.CardGames.Actions.Origin;
using GdUnit4;
using Godot;
using static ArC.CardGames.WeissSchwarz.WeissSchwarzCardFactory;

namespace ComponentTests.WeissSchwarz;

/// <summary>Weiss Schwarz skills about the top of the deck, on the real board: the cards seen wait for Confirm, and a card goes to the top or the waiting room by a button.</summary>
[TestSuite]
[TestCategory("SharedInput")]
[RequireGodotRuntime]
public sealed class WeissSchwarzLookedAtTests : ComponentTestBase
{
    const int MostFrames = 3000;

    [Before]
    public void Hurry() => Engine.TimeScale = 4;

    [After]
    public void StopHurrying() => Engine.TimeScale = 1;

    sealed record Table(WeissSchwarzInputProvider Provider, WeissSchwarzGameSession Session, WeissSchwarzPlayArea You, Task Phase);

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
        var table = new Table(provider, session, you, session.ExecutePhase());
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

    // Outside a skill, so nothing else is asked meanwhile
    [TestCase(Timeout = 60000)]
    public async Task YourRevealWaitsForConfirmAndTheOpponentsDoesNot()
    {
        var table = await Play(BrownDust2.ThornOfTheDesertRubia with { });
        var panel = table.Provider.GetNode<LookedAtPanel>("%LookedAt");
        var confirm = panel.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");
        var (you, opponent) = (table.Session.Game.Player1, table.Session.Game.Player2);
        var (yours, theirs) = (table.You.Deck, table.Session.Game.Board.Player2Area.Deck);
        await table.Session.Actions.Do(new RevealRequest(you, yours, yours.Peek()) { By = Origin.Game });
        await Until(table.Phase, () => panel.Visible && !confirm.Disabled, "your card is up");
        SameCards([ yours.Peek() ], panel.GetNode<SelectionGrid>("%Cards").Items.Select(item => item.Card), "your card");
        await Seconds(4);
        Check(panel.Visible, "the panel closed without Confirm");
        await Tap(confirm.GetGlobalRect().GetCenter());
        await Until(table.Phase, () => !panel.Visible, "the panel closes");

        await table.Session.Actions.Do(new RevealRequest(opponent, theirs, theirs.Peek()) { By = Origin.Game });
        await Until(table.Phase, () => panel.Visible, "the opponent's card shows");
        var shown = panel.GetNode<SelectionGrid>("%Cards").Items.Single();
        Check(shown.Card.IsSame(theirs.Peek()) && !confirm.IsVisibleInTree(), "the opponent's card asks for Confirm, or is another one");
        await Until(table.Phase, () => shown.CardNode!.IsFront, "the opponent's card turns up");
        await Until(table.Phase, () => !panel.Visible, "it goes on by itself");
    }

    // As a search does: look, take one, reveal it
    [TestCase(Timeout = 60000)]
    public async Task ACardTakenFromTheOnesSeenIsNotShownAgain()
    {
        var table = await Play(BrownDust2.KnightOfBloodJustia with { });
        var panel = table.Provider.GetNode<LookedAtPanel>("%LookedAt");
        var deck = table.You.Deck;
        SkillRun? run = null;
        table.Session.EventBus.Subscribe<SkillUseStartedEvent>(started => run ??= started.Run);
        await UseSkill(table);
        await Until(table.Phase, () => run is not null && table.Provider.Presenter.IsIdle, "a skill is used");
        var by = new Origin.BySkill(run!, Part.Effect);
        var (seen, other) = (deck.Cards[^1], deck.Cards[^2]);
        await table.Session.Actions.Do(new LookAtRequest(table.Session.Game.Player1, deck, [ seen ]) { By = by });
        var confirm = panel.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");
        await Until(table.Phase, () => panel.Visible && !confirm.Disabled, "the look shows");
        await Tap(confirm.GetGlobalRect().GetCenter());
        await table.Session.Actions.Do(new RevealRequest(table.Session.Game.Player1, deck, seen) { By = by });
        await Seconds(1);
        Check(!panel.Visible, "the card just seen is shown again");
        await table.Session.Actions.Do(new RevealRequest(table.Session.Game.Player1, deck, other) { By = by });
        await Until(table.Phase, () => panel.Visible, "a card not seen shows");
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
