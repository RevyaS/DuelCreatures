using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

namespace ComponentTests.Vanguard;

/// <summary>
/// The player's vanguard attacks and its drive check reveals a trigger: picking the attacker previews the trigger's power on
/// it, moving the pick takes it back, and once answered the previewed power stays until the battle is over.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardTriggerPreviewTests : ComponentTestBase
{
    const int MostFrames = 3000;
    static readonly Vector2 ScreenSize = new(1080, 2160);

    [TestCase(Timeout = 60000)]
    public async Task ThePickedUnitShowsTheTriggersPower()
    {
        Engine.TimeScale = 4;
        try
        {
            await Attack();
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }

    private async Task Attack()
    {
        var provider = GD.Load<PackedScene>("res://Games/Vanguard/Board/VanguardInputProvider.tscn").Instantiate<VanguardInputProvider>();
        Stage.Size = ScreenSize;
        Stage.AddChild(provider);
        var session = new VanguardSessionBuilder()
            .Player1(new(RoyalPaladinTrialDeckBot.Deck), _ => provider)
            .Player2(new(KageroTrialDeckBot.Deck), services => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
            .Build().Session;
        provider.SetEventBus(session.EventBus);
        await session.StartGame();
        var (you, opponent) = (session.Game.Board.Player1Area, session.Game.Board.Player2Area);
        var editor = new BoardEditor(session.Game.Board);
        await editor.Put(RoyalPaladin.BlasterBlade, you.Vanguard);
        await editor.Put(RoyalPaladin.KnightOfSilenceGallatin, you.FrontLeft);
        await editor.Put(Kagero.DragonicOverlord, opponent.Vanguard);
        // A heal trigger: its power is all it asks about, without damage to heal
        await editor.Put(RoyalPaladin.YggdrasilMaidenElaine, you.Deck);
        while(session.CurrentPhase is not VanguardAttackPhase || !session.IsPlayerTurn(session.Game.Player1)) session.NextPhase();
        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());

        var over = false;
        session.EventBus.Subscribe<Battle>(_ => over = true);
        _ = session.ExecutePhase();
        await LaidOut();
        await Seconds(2);
        await Drag(CentreOf(you.Vanguard), CentreOf(opponent.Vanguard));

        var screen = provider.GetNode<VanguardTriggerSelectView>("%TriggerSelect");
        await Until(() => screen.Visible, "the trigger screen opens");
        await LaidOut();
        var powers = provider.Board.Powers;
        var (before, amount) = (you.Vanguard.GetOverallPower(), ((VanguardCard)you.TriggerZone.Card!).TriggerPowerBonus);
        Same(before, Shown(), "the attacker's power before a pick");
        await Tap(CentreOf(you.Vanguard));
        Same(before + amount, Shown(), "the attacker's power, picked");
        await Tap(CentreOf(you.FrontLeft));
        Same(before, Shown(), "the attacker's power, another unit picked");
        await Tap(CentreOf(you.Vanguard));

        List<int> shown = [];
        screen.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok").EmitSignal(BaseButton.SignalName.Pressed);
        await Until(() =>
        {
            if(powers.BadgeOf(you.Vanguard) is { } badge && (shown.Count == 0 || shown[^1] != badge.Power)) shown.Add(badge.Power);
            return over && powers.BadgeOf(you.Vanguard) is null;
        }, "the battle ends");
        Check(shown.SequenceEqual([ before + amount ]), $"{before} with a trigger's {amount} shows {string.Join(", then ", shown)}");
        Same(before + amount, you.Vanguard.GetOverallPower(), "the power the game gave");

        int? Shown() => powers.BadgeOf(you.Vanguard)?.Power;
        // Through its transform: the opponent's side is turned around
        Vector2 CentreOf(UnitCircle circle)
        {
            var view = provider.Board.Descendants<CardSlot>().Single(slot => slot.Space is { } space && space.IsSame(circle));
            return view.GetGlobalTransform() * (view.Size / 2);
        }
    }

    private async Task Until(Func<bool> done, string what)
    {
        for(int i = 0; i < MostFrames; i++)
        {
            if(done()) return;
            await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check(false, $"waited too long until {what}");
    }
}
