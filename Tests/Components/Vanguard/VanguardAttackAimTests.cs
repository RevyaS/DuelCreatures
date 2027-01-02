using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Vanguard;
using GdUnit4;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

namespace ComponentTests.Vanguard;

/// <summary>While a boosted attack is dragged on the real board, the boost arrow joins the booster to the attacker, and the attack's line only the attacker to the target.</summary>
[TestSuite]
[TestCategory("SharedInput")]
[RequireGodotRuntime]
public sealed class VanguardAttackAimTests : VanguardBoardTestBase
{
    [TestCase(Timeout = 60000)]
    public async Task ABoostIsAimedWithTheBoostArrow() => await Fast(AimABoost);

    private async Task AimABoost()
    {
        var (provider, session, you) = await Start<VanguardAttackPhase>(true, []);
        var editor = new BoardEditor(session.Game.Board);
        await editor.Put(RoyalPaladin.BlasterBlade, you.FrontLeft);
        await editor.Put(RoyalPaladin.Wingal, you.BackLeft);
        var phase = session.ExecutePhase();
        await Until(() => provider.InputBoard.Button(BoardButton.NextPhase).Available || phase.IsCompleted, "an attack can be made");
        await LaidOut();

        var (booster, attacker, target) = (Centre(you.BackLeft), Centre(you.FrontLeft), Centre(session.Game.Board.Player2Area.Vanguard));
        await DragOver(booster, booster.Lerp(attacker, 0.5f), attacker);
        Shows(boosts: 1, attacks: 0, "over the attacker");
        var arrow = provider.InputBoard.AimLine!.GetChildren().OfType<BoostArrow>().Single();
        Check(arrow.GlobalPosition.DistanceTo(booster) < 1, $"the boost arrow starts at {arrow.GlobalPosition}, not at the booster ({booster})");

        await DragOn(attacker, target);
        Shows(boosts: 1, attacks: 1, "over the target");

        await DragOn(target, attacker);
        Shows(boosts: 1, attacks: 0, "back over the attacker");

        await LetGo(attacker);
        Shows(boosts: 0, attacks: 0, "let go on no target");

        void Shows(int boosts, int attacks, string when)
        {
            var lines = provider.InputBoard.AimLine!.GetChildren();
            Same(boosts, lines.OfType<BoostArrow>().Count(line => line.Visible), $"boost arrows {when}");
            Same(attacks, lines.OfType<AttackIndicator>().Count(line => line.Visible), $"attack lines {when}");
        }

        // Through the transform: the opponent's side is turned
        Vector2 Centre(ICardSpace zone)
        {
            var view = (Control)provider.InputBoard.ViewOf(zone);
            return view.GetGlobalTransform() * (view.Size / 2);
        }
    }
}
