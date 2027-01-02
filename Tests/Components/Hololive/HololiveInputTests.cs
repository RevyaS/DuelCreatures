using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using ArC.CardGames.Premade;
using ArC.CardGames.Setup;
using GdUnit4;
using Godot;
using Members = ArC.CardGames.Hololive.HololiveCardsFactory.Members;

namespace ComponentTests.Hololive;

/// <summary>Hololive played by touch against a bot, on the real board: a skill used while a die is about to roll, and who gets a cheer.</summary>
[TestSuite]
[TestCategory("SharedInput")]
[RequireGodotRuntime]
public sealed class HololiveInputTests : ComponentTestBase
{
    const int MostFrames = 600;

    [Before]
    public void Hurry() => Engine.TimeScale = 4;

    [After]
    public void StopHurrying() => Engine.TimeScale = 1;

    // AZKi as your oshi, and the Debut AZKi, who rolls a die when she collabs, on your back stage
    private async Task<(HololiveInputProvider Provider, HololiveGameSession Session, HololiveMemberCard Azki)> AzkiCanCollab(int holoPower)
        => await AtPhase<HololiveMainPhase>(holoPower);

    // The same stage, at your first TPhase
    private async Task<(HololiveInputProvider Provider, HololiveGameSession Session, HololiveMemberCard Azki)> AtPhase<TPhase>(int holoPower)
    {
        Stage.Size = new(1080, 2160);
        var provider = GD.Load<PackedScene>("res://Games/Hololive/Board/HololiveInputProvider.tscn").Instantiate<HololiveInputProvider>();
        Stage.AddChild(provider);
        provider.Size = Stage.Size;
        var session = new HololiveSessionBuilder()
            .Player1(AZKiDeckBot.Profile(), _ => provider)
            .Player2(TokinoSoraDeckBot.Profile(), services => new TokinoSoraDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        provider.SetEventBus(session.EventBus);
        var start = session.StartGame();
        provider.Show(session, BoardSleeves.Defaults<HololiveCard>());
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
        var azki = Members.AZKi.AZKi_HSDO1_009;
        // A card of its own each time: putting the same one again would move it
        HololiveMemberCard Debut() => Members.AZKi.AZKi_HBP01_044 with {};
        await editor.Put(Debut(), you.Center);
        await editor.Put([ azki, Debut() ], you.Back);
        // The mulligan and the setup are skipped: without these both players have lost
        var opponent = session.Game.Board.Player2Area;
        await editor.Put(Debut(), opponent.Center);
        foreach(var area in new[] { you, opponent }) await editor.Put(area.CheerDeck.Cards.First(), area.Life);
        for(int i = 0; i < holoPower; i++) await editor.Put(you.Deck.Cards.First(), you.HoloPower);
        while(session.CurrentPhase is not TPhase || !session.IsPlayerTurn(session.Game.Player1)) session.NextPhase();
        await LaidOut();
        return (provider, session, azki);
    }

    // Collabs, says yes to everything asked and declares a 5; the questions of the swipe-up picker, in order
    private async Task<(List<string> Asked, List<int> Rolled)> Collab(int holoPower, bool usesOshi = true)
    {
        var (provider, session, azki) = await AzkiCanCollab(holoPower);
        List<string> asked = [];
        List<int> rolled = [];
        session.EventBus.Subscribe<DieRolledEvent>(die => rolled.Add(die.Result));
        var picker = provider.Views.SwipeUp;
        var prompt = provider.GetNode<CardPromptView>("%CardPrompt");
        var cardSelect = provider.Views.CardSelect;
        ChoiceDialog? Dialog() => provider.Descendants<ChoiceDialog>().FirstOrDefault(dialog => dialog.Visible);

        var collab = session.Actions.Do(new CollabRequest(session.Game.Player1, azki));
        while(rolled.Count == 0)
        {
            await Until(collab, () => rolled.Count > 0 || picker.Visible || prompt.Visible || cardSelect.Visible || Dialog() is not null, "the next question, or the roll");
            if(rolled.Count > 0) break;
            if(prompt.Visible)
            {
                prompt.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok").EmitSignal(BaseButton.SignalName.Pressed);
                await Until(collab, () => !prompt.Visible, "the card prompt closes");
                continue;
            }
            // The holo power to archive
            if(cardSelect.Visible)
            {
                foreach(var item in cardSelect.GetNode<SelectionGrid>("%Grid").Items.ToList()) await Tap(item.GetGlobalRect().GetCenter());
                cardSelect.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok").EmitSignal(BaseButton.SignalName.Pressed);
                await Until(collab, () => !cardSelect.Visible, "the holo power is picked");
                continue;
            }
            if(Dialog() is { } dialog)
            {
                var buttons = dialog.GetNode("%Choices").GetChildren().OfType<Button>().ToList();
                (buttons.FirstOrDefault(button => button.Text == "5") ?? buttons[0]).EmitSignal(BaseButton.SignalName.Pressed);
                await LaidOut();
                continue;
            }
            var title = picker.GetNode<PromptHeader>("%Header").Hint;
            asked.Add(title);
            if(title == HololiveSkillWindowPrompt.Text.BeforeRoll && !usesOshi)
            {
                picker.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Cancel").EmitSignal(BaseButton.SignalName.Pressed);
            }
            else
            {
                var card = picker.GetNode<SelectionGrid>("%Row").Items.First().GetGlobalRect().GetCenter();
                await Drag(card, picker.GetNode<Control>("%PickArea").GetGlobalRect().GetCenter());
            }
            await Until(collab, () => !picker.Visible, "the picker closes");
        }
        return (asked, rolled);
    }

    [TestCase(Timeout = 60000)]
    public async Task TheOshiSkillDeclaresTheDieAboutToRoll()
    {
        var (asked, rolled) = await Collab(holoPower: 3);
        Check(asked.Contains(HololiveSkillWindowPrompt.Text.BeforeRoll), $"the oshi skill wasn't offered, only [{string.Join(", ", asked)}]");
        Same(5, rolled.Single(), "the roll");
    }

    [TestCase(Timeout = 60000)]
    public async Task TheDieRollsWhenTheOshiSkillIsPassed()
    {
        var (asked, rolled) = await Collab(holoPower: 3, usesOshi: false);
        Check(asked.Contains(HololiveSkillWindowPrompt.Text.BeforeRoll), "the oshi skill wasn't offered");
        Same(1, rolled.Count, "rolls");
    }

    [TestCase(Timeout = 60000)]
    public async Task WithoutHoloPowerTheDieJustRolls()
    {
        var (asked, rolled) = await Collab(holoPower: 0);
        Check(!asked.Contains(HololiveSkillWindowPrompt.Text.BeforeRoll), "the oshi skill was offered");
        Same(1, rolled.Count, "rolls");
    }

    [TestCase(Timeout = 60000)]
    public async Task TheCheersMemberIsSelectedAndReadBeforeItsConfirmed()
    {
        var (provider, session, azki) = await AtPhase<HololiveCheerPhase>(holoPower: 0);
        var you = session.Game.Board.Player1Area;
        var screen = provider.Views.FieldSelect;
        var ok = screen.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");
        var details = provider.CardDetails;
        var center = you.MembersOnStage.First(member => !you.Back.Cards.ContainsSame(member));
        int Cheers(CardBase member) => you.InPlay((HololiveMemberCard)member).Attached(HololiveAttachments.Cheers).Count;
        Card NodeOf(CardBase member) => provider.InputBoard.ViewOf(you.ZoneOf(member)).FindCardNode(member)!;
        Vector2 At(CardBase member) => NodeOf(member).GetGlobalTransform() * (NodeOf(member).Size / 2);
        List<SelectionBadge> Tags() => provider.Board.Descendants<SelectionBadge>().Where(tag => tag.IsVisibleInTree() && tag.Text == screen.SelectedText).ToList();
        void CheckSelected(CardBase member, string when)
        {
            var tag = Tags().Single().GetNode<Control>("%Pill").GetGlobalRect();
            var (at, width) = (At(member), NodeOf(member).GetGlobalRect().Size.X);
            Near(at.X, tag.GetCenter().X, $"the tag, {when}", within: 3);
            Near(at.Y, tag.GetCenter().Y, $"the tag's height, {when}", within: 3);
            Check(tag.Size.X <= width && tag.Size.X > width / 2, $"the tag is {tag.Size.X} wide on a card of {width}, {when}");
            Check(!ok.Disabled, $"it can't be confirmed, {when}");
        }

        var phase = session.ExecutePhase();
        await Until(phase, () => screen.Visible && ok.IsVisibleInTree(), "the cheer's member is asked");
        Same(screen.ConfirmText, ok.Text, "the button");
        Check(ok.Disabled && Tags().Count == 0, "a member is selected from the start");

        await Tap(At(azki));
        Check(screen.Visible && Cheers(azki) == 0, "the tap already gave the cheer");
        CheckSelected(azki, "on the back stage");
        Check(details.Visible && details.Details.Current!.Card.IsSame(azki), "the tapped member's details don't show");

        // Tapped again to read it, it stays selected
        await Tap(At(azki));
        CheckSelected(azki, "tapped again");

        await Tap(At(center));
        CheckSelected(center, "on the center");
        Check(details.Visible && details.Details.Current!.Card.IsSame(center), "the other member's details don't show");

        // The cheer in the row can still be dragged onto another
        await Drag(screen.GetNode<SelectionGrid>("%CardRow").Items.Single().GetGlobalRect().GetCenter(), At(azki));
        CheckSelected(azki, "with the cheer dragged onto it");

        await Tap(At(center));
        await Tap(ok.GetGlobalRect().GetCenter());
        await Until(phase, () => phase.IsCompleted, "the cheer is given");
        Same(1, Cheers(center), "the confirmed member's cheers");
        Same(0, Cheers(azki), "the other member's cheers");
        Check(Tags().Count == 0, "the tag stays");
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
        Check(false, $"waited too long until {what}; open: {InputView.Current?.Name ?? "no screen"}");
    }
}
