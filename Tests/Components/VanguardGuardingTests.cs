using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Bots;
using ArC.CardGames.Debugging;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using Godot;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

/// <summary>
/// The player guarding a bot's attack on the real guard screen, with a hand card and an interceptor: the power previewed on
/// the guarded unit stays as they're called one by one and their shields come in, until the battle's result.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardGuardingTests : ComponentTestBase
{
    const int MostFrames = 3000;

    [TestCase(Timeout = 60000)]
    public async Task ThePreviewedPowerStays()
    {
        Engine.TimeScale = 4;
        try
        {
            await Guard();
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }

    private async Task Guard()
    {
        var provider = GD.Load<PackedScene>("res://Games/Vanguard/Board/VanguardInputProvider.tscn").Instantiate<VanguardInputProvider>();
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
        await editor.Put(RoyalPaladin.YggdrasilMaidenElaine, you.Hand);
        await editor.Put(Kagero.DragonicOverlord, opponent.Vanguard);
        while(session.CurrentPhase is not VanguardAttackPhase || !session.IsPlayerTurn(session.Game.Player2)) session.NextPhase();
        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());

        VanguardBattle? battle = null;
        var (guards, over) = (0, false);
        session.EventBus.Subscribe<AttackRequest>(_ => battle ??= session.Actions.Current<VanguardBattle>());
        session.EventBus.Subscribe<GuardShieldRequest>(_ => guards++);
        session.EventBus.Subscribe<Battle>(_ => over = true);
        var phase = session.ExecutePhase();

        var guardView = provider.GetNode<VanguardGuardView>("%GuardView");
        await Until(() => guardView.Visible || phase.IsCompleted, "the guard screen opens");
        await LaidOut();
        if(battle?.TargetSpace is not { } target) throw new InvalidOperationException("The guard screen is up without a battle");
        var before = target.GetOverallPower();
        var shields = 0;
        foreach(var item in guardView.GetNode<SelectionGrid>("%Grid").Items.ToList())
        {
            shields += ((VanguardCard)item.Card).Guard;
            await Tap(item.GetGlobalRect().GetCenter());
        }
        var powers = provider.Board.Powers;
        Check(shields > 0 && powers.BadgeOf(target)?.Power == before + shields, $"{before} guarded with {shields} previews {powers.BadgeOf(target)?.Power}");

        List<int> shown = [];
        guardView.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok").EmitSignal(BaseButton.SignalName.Pressed);
        await Until(() =>
        {
            if(powers.BadgeOf(target) is { Beaten: false } badge && (shown.Count == 0 || shown[^1] != badge.Power)) shown.Add(badge.Power);
            return over && powers.BadgeOf(target) is null;
        }, "the battle ends");
        Check(guards == 1 && shown.SequenceEqual([ before + shields ]), $"{before} guarded with {shields} ({guards} shields added) shows {string.Join(", then ", shown)}");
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
