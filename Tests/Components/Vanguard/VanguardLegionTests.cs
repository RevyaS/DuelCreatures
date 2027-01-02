using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

namespace ComponentTests.Vanguard;

/// <summary>
/// Legion on the real board: activated from the details, the vanguard and its mate in one box and in the details' tabs, and
/// the mate out of sight while a G unit is over them.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardLegionTests : VanguardBoardTestBase
{
    static VanguardCardComponent Shown(Game game, VanguardPlayArea area)
        => (VanguardCardComponent)game.Provider.InputBoard.ViewOf(area.Vanguard).FindCardNode(area.Vanguard.Card!)!;

    [TestCase(Timeout = 60000)]
    public async Task TheMateJoinsTheVanguardInOneBox() => await Fast(LegionFromTheDetails);

    private async Task LegionFromTheDetails()
    {
        var game = await Start<VanguardMainPhase>(true, []);
        var (provider, session, you) = game;
        var editor = new BoardEditor(session.Game.Board);
        var (leader, mate) = (RoyalPaladin.SeekerSacredWingal, RoyalPaladin.BlasterBladeSeeker);
        await editor.Put(leader, you.Vanguard);
        await editor.Put(mate, you.Deck);
        await editor.Put([ RoyalPaladin.Wingal, RoyalPaladin.Wingal, RoyalPaladin.Wingal, RoyalPaladin.Wingal ], you.DropZone);
        var phase = session.ExecutePhase();
        await provider.Presenter.WhenIdle();
        await LaidOut();
        Check(Shown(game, you).Mate is null, "in Legion before the skill");

        var circle = (Control)provider.InputBoard.ViewOf(you.Vanguard);
        await Tap(circle.GetGlobalRect().GetCenter());
        await Seconds(1);
        var details = provider.CardDetails.Details;
        await Tap(details.Descendants<SkillListPart>().First().GetNode("%Rows").GetChild<Control>(0).GetGlobalRect().GetCenter());
        var activate = details.GetNode<Button>("%Activate");
        Check(activate.IsVisibleInTree() && !activate.Disabled, "the Legion skill can't be activated from the details");
        activate.EmitSignal(BaseButton.SignalName.Pressed);

        var select = provider.GetNode<CardSelectView>("%CardSelect");
        await Until(() => select.Visible || phase.IsFaulted, "the cards to return are asked for");
        await LaidOut();
        foreach(var card in you.DropZone.Cards.ToList()) await Pick(select, card);
        Ok(select).EmitSignal(BaseButton.SignalName.Pressed);
        await Until(() => (select.Visible && select.GetNode<SelectionGrid>("%Grid").Items.Any(item => item.Card.IsSame(mate))) || phase.IsFaulted, "the mate is asked for");
        await LaidOut();
        await Pick(select, mate);
        Ok(select).EmitSignal(BaseButton.SignalName.Pressed);
        await Until(() => you.IsInLegion || phase.IsFaulted, "the vanguard is in Legion");
        if(phase.IsFaulted) await phase;
        await provider.Presenter.WhenIdle();
        await LaidOut();

        var node = Shown(game, you);
        Check(mate.IsSame(node.Mate), "the vanguard doesn't show its mate");
        var box = node.GetNode<LegionBox>("%Legion");
        Check(box.IsVisibleInTree(), "no box with both");
        Check(circle.GetGlobalRect().Grow(1).Encloses(box.GetGlobalRect()), $"the box {box.GetGlobalRect()} leaves its circle {circle.GetGlobalRect()}");
        var (left, right) = (box.GetNode<Control>("%LeaderHalf").GetGlobalRect(), box.GetNode<Control>("%MateHalf").GetGlobalRect());
        Near(left.End.X, right.Position.X, "where the halves meet");
        var arts = new[] { box.GetNode<Control>("%LeaderArt").GetGlobalRect(), box.GetNode<Control>("%MateArt").GetGlobalRect() };
        Check(arts[0].Encloses(left) && arts[1].Encloses(right), "an art doesn't fill its half");

        await Tabs(provider, circle, leader, mate);
    }

    // The far side too, a mate leaving with the vanguard ridden upon, and a copy to drag
    [TestCase(Timeout = 60000)]
    public async Task AnotherVanguardHasNoMate() => await Fast(Ridden);

    private async Task Ridden()
    {
        var game = await Start<VanguardMainPhase>(true, []);
        var opponent = game.Session.Game.Board.Player2Area;
        var editor = new BoardEditor(game.Session.Game.Board);
        await editor.Put(RoyalPaladin.BlasterBladeSeeker, opponent.Vanguard.InPlay!.Attached(VanguardAttachments.Mate));
        await game.Provider.Presenter.WhenIdle();
        await LaidOut();
        Check(Shown(game, opponent).Mate is not null, "the opponent's mate doesn't show");
        Check(Shown(game, game.You).Mate is null, "your vanguard has the opponent's mate");

        await editor.Put(Kagero.DragonicOverlord, opponent.Vanguard);
        await game.Provider.Presenter.WhenIdle();
        await LaidOut();
        Check(Shown(game, opponent).Mate is null, "a new vanguard shows the old one's mate");
    }

    [TestCase(Timeout = 60000)]
    public async Task AStrideHidesTheMateUntilTheGUnitReturns() => await Fast(StrideInLegion);

    private async Task StrideInLegion()
    {
        var cost = new[] { RoyalPaladin.LittleSageMarron, RoyalPaladin.BlasterBlade };
        var game = await Start<RidePhase>(true, [ RoyalPaladin.ShroudedDivineKnightGablade ], cost);
        var (provider, session, you) = game;
        var (leader, mate) = (you.Vanguard.Card!, RoyalPaladin.BlasterBladeSeeker);
        await new BoardEditor(session.Game.Board).Put(mate, you.Vanguard.InPlay!.Attached(VanguardAttachments.Mate));
        var phase = session.ExecutePhase();
        var picker = provider.GetNode<SwipeUpPicker>("%SwipeUp");
        await Until(() => picker.Visible || phase.IsCompleted, "the stride is asked about");
        await LaidOut();
        picker.GetNode<DropArea>("%PickArea").DropCard(picker.Descendants<Card>().First(card => card.CurrentCard is VanguardGUnitCard));
        var discard = provider.GetNode<CardSelectView>("%CardSelect");
        await Until(() => discard.Visible, "the cost is asked for");
        await LaidOut();
        foreach(var card in cost) await Pick(discard, card);
        Ok(discard).EmitSignal(BaseButton.SignalName.Pressed);
        await phase;
        await provider.Presenter.WhenIdle();
        await LaidOut();
        Check(Shown(game, you).Mate is null, "the G unit shows the mate under it");
        await Tabs(provider, (Control)provider.InputBoard.ViewOf(you.Vanguard), you.Vanguard.Card!, leader, mate);

        while(session.CurrentPhase is not EndPhase) session.NextPhase();
        await session.ExecutePhase();
        await provider.Presenter.WhenIdle();
        await LaidOut();
        Check(leader.IsSame(you.Vanguard.Card) && mate.IsSame(Shown(game, you).Mate), "not shown in Legion again after the G unit");
    }

    // The details of the card on circle have one tab for each of cards, in order
    private async Task Tabs(VanguardInputProvider provider, Control circle, params CardBase[] cards)
    {
        await Tap(circle.GetGlobalRect().GetCenter());
        await Seconds(1);
        var details = provider.CardDetails.Details;
        var tabs = details.GetNode<CardDetailTabs>("%Tabs");
        Check(tabs.IsVisibleInTree(), "no tabs in the details");
        Same(cards.Length, tabs.GetChildren().OfType<Button>().Count(tab => tab.Visible), "tabs");
        for(int i = 0; i < cards.Length; i++)
        {
            var tab = tabs.GetChild<Button>(i);
            await Tap(tab.GetGlobalRect().GetCenter());
            Check(cards[i].IsSame(details.Current?.Card), $"tab {i} shows {details.Current?.Card.Name}");
        }
        provider.CardDetails.Hide();
    }
}
