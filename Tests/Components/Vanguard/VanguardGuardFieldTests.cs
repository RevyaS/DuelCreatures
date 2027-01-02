using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using GdUnit4;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

namespace ComponentTests.Vanguard;

/// <summary>The board on the guard screen: every circle of both sides in sight, the Accel circles too; the attack's arrows fly until the answer.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardGuardFieldTests : VanguardBoardTestBase
{
    [TestCase(Timeout = 60000)]
    public async Task ShowsEveryCircleOfBothSides() => await Fast(async () =>
    {
        var game = await Start<VanguardMainPhase>(yourTurn: false, [], RoyalPaladin.YggdrasilMaidenElaine);
        foreach(var player in new[] { game.Session.Game.Player1, game.Session.Game.Player2 })
        {
            for(int i = 0; i < 6; i++) await game.Session.Actions.Do(new GainGiftRequest(player, new AccelI()) { By = Origin.Game });
        }
        await game.Provider.Presenter.WhenIdle();

        var (guardZone, opponentField) = (game.Provider.Board.GetNode<Control>("%GuardZone"), game.Provider.Board.GetNode<Control>("%Player2Area"));
        var place = opponentField.Position;
        var view = game.Provider.GetNode<VanguardGuardView>("%GuardView");
        var answer = view.Stage(new(game.You.Hand.Cards.ToList(), Quantity.All, "Guard", new GuardQuestion(game.You.Vanguard)), game.Session.Game.Board.Player2Area.Vanguard, game.You.Vanguard, _ => game.Provider.CardTags.Hand);
        await LaidOut();
        var field = view.GetNode<Control>("%FieldFocus").GetGlobalRect();
        var prompt = view.GetNode<Control>("%SwipeArea").GetGlobalRect();
        var circles = game.Provider.Board.Descendants<CardSlot>().Where(slot => slot.Space is UnitCircle).ToList();
        Same(24, circles.Count, "circles on both sides");
        foreach(var circle in circles)
        {
            var box = circle.GetGlobalTransform() * new Rect2(Vector2.Zero, circle.Size);
            Check(field.Encloses(box), $"{circle.Name} at {box} is outside the field, {field}");
            Check(!prompt.Grow(-1).Intersects(box), $"{circle.Name} at {box} is under the prompt, {prompt}");
        }

        Check(!guardZone.IsVisibleInTree(), "the guardian circle shows");
        // Longer than a flight and its pause
        var lines = game.Provider.Board.Lines;
        var front = lines.GetChildren().OfType<AttackVolley>().Single().GetChild<Sprite2D>(0);
        var (flights, last) = (0, front.Position.X);
        await Until(() =>
        {
            if(front.Position.X < last) flights++;
            last = front.Position.X;
            return flights >= 2;
        }, "the attack's arrows fly again and again");

        var attacker = (Control)game.Provider.InputBoard.ViewOf(game.Session.Game.Board.Player2Area.Vanguard);
        await Tap(attacker.GetGlobalTransform() * (attacker.Size / 2));
        Check(game.Provider.GetNode<Control>("%CardDetails").IsVisibleInTree(), "a tap on an opponent's unit doesn't show its details");

        view.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Cancel").EmitSignal(BaseButton.SignalName.Pressed);
        await answer;
        await LaidOut();
        Check(!lines.GetChildren().OfType<AttackVolley>().Any(), "the arrows fly on after the answer");
        Check(guardZone.IsVisibleInTree() && opponentField.Position.IsEqualApprox(place), "the board isn't put back");
    });
}
