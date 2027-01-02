using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

namespace ComponentTests.Vanguard;

/// <summary>
/// Picking a trigger's unit on the real board: it stays as it is, the prompt covers none of the units, a tap on another
/// unit moves the pick, and only OK answers.
/// </summary>
[TestSuite]
[TestCategory("SharedInput")]
[RequireGodotRuntime]
public sealed class VanguardTriggerSelectTests : ComponentTestBase
{
    [TestCase(Timeout = 30000)]
    public async Task TheLastUnitTappedAnswersOnOk()
    {
        var provider = GD.Load<PackedScene>("res://Games/Vanguard/Board/VanguardInputProvider.tscn").Instantiate<VanguardInputProvider>();
        Stage.AddChild(provider);
        var session = new VanguardSessionBuilder()
            .Player1(new(RoyalPaladinTrialDeckBot.Deck), _ => provider)
            .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        provider.SetEventBus(session.EventBus);
        await session.StartGame();
        var you = session.Game.Board.Player1Area;
        var editor = new BoardEditor(session.Game.Board);
        await editor.Put(RoyalPaladin.BlasterBlade, you.Vanguard);
        await editor.Put(RoyalPaladin.KnightOfSilenceGallatin, you.FrontLeft);
        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());
        await LaidOut();

        var place = provider.Board.GetGlobalTransform();
        var screen = provider.GetNode<VanguardTriggerSelectView>("%TriggerSelect");
        var units = you.OccupiedCircles.ToList<ICardSpace>();
        Same(2, units.Count, "units to pick from");
        var answer = screen.ChooseTriggerTarget(new(units, Quantity.Exactly(1), "Power to", new TriggerQuestion.Power(10000)), "Tap a unit");
        await LaidOut();
        Check(provider.Board.GetGlobalTransform().IsEqualApprox(place), "the board moved");
        var prompt = screen.SwipeArea.GetGlobalRect();
        var ok = screen.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");
        Check(ok.Disabled, "OK can be pressed before a unit is picked");

        foreach(var unit in units)
        {
            var at = SlotOf(unit).GetGlobalRect();
            Check(!prompt.Intersects(at), $"the prompt {prompt} covers a unit at {at}");
            await Tap(at.GetCenter());
            Check(!answer.IsCompleted, "a tap answers without OK");
        }
        Check(!ok.Disabled, "OK can't be pressed with a unit picked");
        ok.EmitSignal(BaseButton.SignalName.Pressed);
        for(int i = 0; i < 100 && !answer.IsCompleted; i++) await LaidOut();
        Check(answer.IsCompleted, "OK doesn't answer");
        Check((await answer).IsSame(units[^1]), "the answer isn't the last unit tapped");
        Check(!screen.Visible, "the screen stays up once answered");

        CardSlot SlotOf(ICardSpace circle) => provider.Board.Descendants<CardSlot>().Single(slot => slot.Space is { } space && space.IsSame(circle));
    }
}
