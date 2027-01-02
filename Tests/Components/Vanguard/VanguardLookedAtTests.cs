using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using GdUnit4;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

namespace ComponentTests.Vanguard;

/// <summary>Battle Sister, Cocoa called on the real board: the top card turns up and waits for Confirm, then goes to the end of the deck picked.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardLookedAtTests : VanguardBoardTestBase
{
    [TestCase(Timeout = 60000)]
    public async Task TheCardSeenStaysOnTop() => await Fast(() => CallCocoa(toBottom: false));

    [TestCase(Timeout = 60000)]
    public async Task TheCardSeenGoesToTheBottom() => await Fast(() => CallCocoa(toBottom: true));

    private async Task CallCocoa(bool toBottom)
    {
        var (provider, session, you) = await Start<VanguardMainPhase>(true, [], OracleThinkTank.BattleSisterCocoa);
        var top = you.Deck.Cards[^1];
        var phase = session.ExecutePhase();
        await Until(() => provider.InputBoard.Button(BoardButton.NextPhase).Available || phase.IsCompleted, "a call can be made");
        await LaidOut();

        var hand = provider.Board.GetNode("%PlayerHand").Descendants<Card>().Single(node => node.CurrentCard.IsSame(you.Hand.Cards.Single()));
        var circle = (Control)provider.InputBoard.ViewOf(you.BackLeft);
        // The hand's cards overlap the status bar: their upper part is always free
        await Drag(hand.GetGlobalTransform() * (hand.Size * new Vector2(0.5f, 0.3f)), circle.GetGlobalTransform() * (circle.Size / 2));

        // Its skill may be declined: swiped up to use it
        var picker = provider.GetNode<SwipeUpPicker>("%SwipeUp");
        await Until(() => picker.Visible || phase.IsFaulted, "the skill is offered");
        if(phase.IsFaulted) await phase;
        await LaidOut();
        var skill = picker.GetNode<SelectionGrid>("%Row").Items.Single().GetGlobalRect().GetCenter();
        await Drag(skill, new(skill.X, Stage.Size.Y * 0.15f));

        var panel = provider.GetNode<LookedAtPanel>("%LookedAt");
        var confirm = panel.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");
        await Until(() => panel.Visible || phase.IsFaulted, "the top card shows");
        if(phase.IsFaulted) await phase;
        var item = panel.GetNode<SelectionGrid>("%Cards").Items.Single();
        Check(item.Card.IsSame(top), "another card than the top one shows");
        Check(!item.CardNode!.IsFront && confirm.Disabled, "Confirm works before the card is up");
        await Until(() => !confirm.Disabled, "Confirm works");
        Check(item.CardNode!.IsFront, "the card isn't up");
        // Longer than it would stay by itself
        await Seconds(4);
        Check(panel.Visible, "the panel closed without Confirm");
        Same("Confirm", confirm.Text, "the button");
        await Tap(confirm.GetGlobalRect().GetCenter());
        Check(!panel.Visible, "the panel is still up");

        var prompt = provider.GetNode<CardPromptView>("%CardPrompt");
        await Until(() => prompt.Visible || phase.IsFaulted, "top or bottom is asked");
        if(phase.IsFaulted) await phase;
        await LaidOut();
        Check(prompt.GetNode<SelectionGrid>("%Grid").Items.Single().Card.IsSame(top), "the question doesn't show the card");
        var buttons = prompt.GetNode<PromptButtons>("%Buttons");
        var (ok, cancel) = (buttons.GetNode<Button>("%Ok"), buttons.GetNode<Button>("%Cancel"));
        Same("Top | Bottom", $"{ok.Text} | {cancel.Text}", "the answers");
        await Tap((toBottom ? cancel : ok).GetGlobalRect().GetCenter());
        await Until(() => provider.InputBoard.Button(BoardButton.NextPhase).Available || phase.IsFaulted, "the phase goes on");
        if(phase.IsFaulted) await phase;
        Check((toBottom ? you.Deck.Cards[0] : you.Deck.Cards[^1]).IsSame(top), "the card isn't where it was put");
    }
}
