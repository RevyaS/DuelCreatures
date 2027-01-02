using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Vanguard;
using GdUnit4;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

namespace ComponentTests.Vanguard;

/// <summary>Drangal's ride skill on the real board: the cards it doesn't ride are put in order under the deck, and what each end means is written.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardArrangeTests : VanguardBoardTestBase
{
    [TestCase(Timeout = 60000)]
    public async Task TheLastCardGoesToTheVeryBottom() => await Fast(PutTheRestBack);

    private async Task PutTheRestBack()
    {
        var (provider, session, you) = await Start<RidePhase>(true, []);
        await new BoardEditor(session.Game.Board).Put(RoyalPaladin.Drangal, you.Vanguard);
        var seen = you.Deck.Cards.Reverse().Take(5).ToList();
        var phase = session.ExecutePhase();

        var panel = provider.GetNode<LookedAtPanel>("%LookedAt");
        var confirm = panel.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");
        await Until(() => (panel.Visible && !confirm.Disabled) || phase.IsFaulted, "the top cards show");
        if(phase.IsFaulted) await phase;
        await Tap(confirm.GetGlobalRect().GetCenter());

        var arrange = provider.GetNode<CardArrangeView>("%CardArrange");
        await Until(() => arrange.Visible || phase.IsFaulted, "the order is asked");
        if(phase.IsFaulted) await phase;
        await LaidOut();
        var items = arrange.GetNode<SelectionGrid>("%Grid").Items;
        SameCards(seen, items.Select(item => item.Card), "the cards to put in order");
        Near(items[0].GetGlobalRect().Position.Y, items[^1].GetGlobalRect().Position.Y, "five cards are in one row");

        var (first, last) = (arrange.GetNode<Label>("%FirstEnd"), arrange.GetNode<Label>("%LastEnd"));
        Same("« Topmost of these | Bottom of the deck »", $"{first.Text} | {last.Text}", "the ends");
        Check(first.IsVisibleInTree() && last.IsVisibleInTree(), "the ends aren't written");
        Check(first.GetGlobalRect().End.Y <= items[0].GetGlobalRect().Position.Y && last.GetGlobalRect().Position.Y >= items[^1].GetGlobalRect().End.Y, "an end covers the cards");

        // The first card to the last place
        await Drag(items[0].GetGlobalRect().GetCenter(), items[^1].GetGlobalRect().GetCenter());
        await LaidOut();
        Ok(arrange).EmitSignal(BaseButton.SignalName.Pressed);
        // With nothing to ride in the hand, the phase ends by itself
        await Until(() => phase.IsCompleted || provider.InputBoard.Button(BoardButton.NextPhase).Available, "the skill is done");
        if(phase.IsFaulted) await phase;
        await provider.Presenter.WhenIdle();
        SameCards([ seen[0], seen[4], seen[3], seen[2], seen[1] ], you.Deck.Cards.Take(5), "the deck from its bottom");
    }
}
