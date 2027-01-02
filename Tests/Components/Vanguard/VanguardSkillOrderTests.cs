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

/// <summary>Skills of several units triggered by one attack, on the real board: the picker asking which resolves first tags each card with its circle.</summary>
[TestSuite]
[TestCategory("SharedInput")]
[RequireGodotRuntime]
public sealed class VanguardSkillOrderTests : VanguardBoardTestBase
{
    [TestCase(Timeout = 60000)]
    public async Task SkillsToOrderAreTaggedWithTheirCircles() => await Fast(BoostedMocha);

    private async Task BoostedMocha()
    {
        // Mocha's skill needs 4 cards in hand
        var (provider, session, you) = await Start<VanguardAttackPhase>(true, [],
            RoyalPaladin.Wingal, RoyalPaladin.Wingal, RoyalPaladin.Wingal, RoyalPaladin.Wingal);
        var editor = new BoardEditor(session.Game.Board);
        await editor.Put(OracleThinkTank.BattleSisterMocha, you.FrontLeft);
        await editor.Put(OracleThinkTank.LozengeMagus, you.BackLeft);
        var phase = session.ExecutePhase();
        await LaidOut();
        await Until(() => provider.InputBoard.Button(BoardButton.NextPhase).Available || phase.IsCompleted, "an attack can be made");
        await LaidOut();

        var (booster, attacker, target) = (Centre(you.BackLeft), Centre(you.FrontLeft), Centre(session.Game.Board.Player2Area.Vanguard));
        // The first move only starts the drag
        await DragAlong(booster, booster.Lerp(attacker, 0.5f), attacker, target);

        var picker = provider.GetNode<SwipeUpPicker>("%SwipeUp");
        await Until(() => picker.Visible || phase.IsCompleted, "the skill to resolve first is asked for");
        if(phase.IsFaulted) await phase;
        await LaidOut();
        var items = picker.GetNode<SelectionGrid>("%Row").Items;
        Same(2, items.Count, "skills to order");
        Check(ReferenceEquals(provider.CardTags.FrontLeft, items.Single(item => item.Card.IsSame(you.FrontLeft.Card)).Tag), "Mocha isn't tagged with its circle");
        Check(ReferenceEquals(provider.CardTags.BackLeft, items.Single(item => item.Card.IsSame(you.BackLeft.Card)).Tag), "Lozenge Magus isn't tagged with its circle");

        // Through the transform: the opponent's side is turned
        Vector2 Centre(ICardSpace zone)
        {
            var view = (Control)provider.InputBoard.ViewOf(zone);
            return view.GetGlobalTransform() * (view.Size / 2);
        }
    }
}
