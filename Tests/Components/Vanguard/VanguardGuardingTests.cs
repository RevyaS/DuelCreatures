using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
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
/// The player guarding a bot's attack on the real guard screen, with a hand card and an interceptor: the power previewed on
/// the guarded unit stays as they're called one by one and their shields come in, until the battle's result. A perfect guard
/// guards too, picked alone: the other cards can't be picked with it, nor it with them; its cut-in
/// and sound come after the discard, and the unit is marked until the battle ends.
/// </summary>
[TestSuite]
[TestCategory("SharedInput")]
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

    [TestCase(Timeout = 60000)]
    public async Task APerfectGuardIsPickedAlone()
    {
        Engine.TimeScale = 4;
        try
        {
            await GuardWithAPerfectGuard();
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }

    sealed record Attacked(VanguardInputProvider Provider, VanguardGameSession Session, VanguardPlayArea You, Task Phase);

    // The guard screen up against the bot's Dragonic Overlord, with hand among your cards
    private async Task<Attacked> UnderAttack(VanguardCard[] hand, VanguardCard? frontLeft = null)
    {
        var provider = GD.Load<PackedScene>("res://Games/Vanguard/Board/VanguardInputProvider.tscn").Instantiate<VanguardInputProvider>();
        // As large as the screen, so nothing laid out on it is outside
        Stage.Size = Stage.GetViewportRect().Size;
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
        if(frontLeft is not null) await editor.Put(frontLeft, you.FrontLeft);
        await editor.Put(hand, you.Hand);
        await editor.Put(Kagero.DragonicOverlord, opponent.Vanguard);
        while(session.CurrentPhase is not VanguardAttackPhase || !session.IsPlayerTurn(session.Game.Player2)) session.NextPhase();
        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());
        var phase = session.ExecutePhase();
        await Until(() => provider.GetNode<VanguardGuardView>("%GuardView").Visible || phase.IsCompleted, "the guard screen opens");
        await LaidOut();
        return new(provider, session, you, phase);
    }

    private static Button Ok(InputView view) => view.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");

    private static void PressOk(InputView view) => Ok(view).EmitSignal(BaseButton.SignalName.Pressed);

    private static SelectableCard ItemOf(InputView view, CardBase card)
        => view.GetNode<SelectionGrid>("%Grid").Items.Single(item => item.Card.IsSame(card));

    private async Task Pick(InputView view, CardBase card) => await Tap(ItemOf(view, card).GetGlobalRect().GetCenter());

    private async Task GuardWithAPerfectGuard()
    {
        var (sentinel, next) = (RoyalPaladin.FlashShieldIseult, RoyalPaladin.YggdrasilMaidenElaine);
        // One more to guard with: without any left, the guard step would be over after the discard
        var (provider, session, you, phase) = await UnderAttack([ sentinel, next, RoyalPaladin.LittleSageMarron ]);
        var over = false;
        session.EventBus.Subscribe<Battle>(_ => over = true);
        var damage = you.DamageZone.Count;
        var (sounds, soundsAtDiscard) = (0, 0);
        provider.Board.Sfx.CuePlayed += (cue, _) => { if(cue == VanguardSfx.Sentinel) sounds++; };
        var guards = provider.Board.PerfectGuards;
        var (cutIn, box) = (guards.GetNode<SentinelCutIn>("%CutIn"), (Control)provider.InputBoard.ViewOf(you.Vanguard));

        var guardView = provider.GetNode<VanguardGuardView>("%GuardView");
        await Pick(guardView, sentinel);
        Check(!Ok(guardView).Disabled, "a perfect guard alone can't guard");
        await Pick(guardView, next);
        Check(ItemOf(guardView, next) is { PickNumber: null, CanSelect: false }, "another card is picked with a perfect guard");
        await Pick(guardView, sentinel);
        await Pick(guardView, next);
        await Pick(guardView, sentinel);
        Check(ItemOf(guardView, next).PickNumber == 1, "another card can't be picked once the perfect guard is dropped");
        Check(ItemOf(guardView, sentinel) is { PickNumber: null, CanSelect: false }, "a perfect guard is picked with another card");
        await Pick(guardView, next);
        await Pick(guardView, sentinel);
        Check(ItemOf(guardView, sentinel).PickNumber == 1 && !Ok(guardView).Disabled, "the perfect guard can't be picked again once the other card is dropped");
        PressOk(guardView);

        var useSkill = provider.GetNode<SwipeUpPicker>("%SwipeUp");
        await Until(() => useSkill.Visible, "the Sentinel's skill is asked about");
        await LaidOut();
        useSkill.GetNode<DropArea>("%PickArea").DropCard(useSkill.Descendants<Card>().First(card => sentinel.IsSame(card.CurrentCard)));

        var discard = provider.GetNode<CardSelectView>("%CardSelect");
        await Until(() => discard.Visible, "the discard is asked for");
        await LaidOut();
        soundsAtDiscard = sounds;
        Check(!cutIn.Visible && guards.ShieldOn(box) is null, "the perfect guard shows before its discard");
        await Pick(discard, next);
        PressOk(discard);

        await Until(() => cutIn.Visible, "the cut-in plays");
        Check(!discard.Visible, "the discard prompt is still up under the cut-in");
        Check(cutIn.GetNode<Control>("%Icon").GetGlobalRect().GetCenter().Y > cutIn.Size.Y / 2, "your cut-in doesn't come from the bottom");
        await Until(() => !cutIn.Visible, "the cut-in ends");
        Check(guards.ShieldOn(box) is { } shield && shield.GetGlobalRect().IsEqualApprox(box.GetGlobalTransform() * new Rect2(Vector2.Zero, box.Size)), "the protected unit isn't marked on its box");
        Check(soundsAtDiscard == 0 && sounds == 1, $"the perfect guard sounded {soundsAtDiscard} times before the discard, {sounds} in all");

        await Until(() => over || phase.IsFaulted, "the battle ends");
        if(phase.IsFaulted) await phase;
        Check(you.DropZone.Contains(next) && you.DropZone.Contains(sentinel), "the Sentinel and the discarded card aren't both in the drop zone");
        Same(damage, you.DamageZone.Count, "damage behind a Sentinel");
        await Until(() => guards.ShieldOn(box) is null, "the mark leaves with the battle");
    }

    private async Task Guard()
    {
        var (provider, session, you, _) = await UnderAttack([ RoyalPaladin.YggdrasilMaidenElaine ], RoyalPaladin.KnightOfSilenceGallatin);
        var battle = session.Actions.CurrentOf<VanguardBattle>();
        var (guards, over) = (0, false);
        session.EventBus.Subscribe<GuardShieldRequest>(_ => guards++);
        session.EventBus.Subscribe<Battle>(_ => over = true);

        var guardView = provider.GetNode<VanguardGuardView>("%GuardView");
        if(battle?.TargetSpace is not { } target) throw new InvalidOperationException("The guard screen is up without a battle");
        var before = target.GetOverallPower();
        var shields = 0;
        var interceptor = guardView.GetNode<SelectionGrid>("%Grid").Items.Single(item => item.Card.IsSame(you.FrontLeft.Card));
        Check(interceptor.Tag == provider.CardTags.FrontLeft, "the interceptor doesn't show which circle it's on");
        foreach(var item in guardView.GetNode<SelectionGrid>("%Grid").Items.ToList())
        {
            shields += ((VanguardCard)item.Card).Guard;
            await Tap(item.GetGlobalRect().GetCenter());
        }
        var powers = provider.Board.Powers;
        Check(shields > 0 && powers.BadgeOf(target)?.Power == before + shields, $"{before} guarded with {shields} previews {powers.BadgeOf(target)?.Power}");

        List<int> shown = [];
        PressOk(guardView);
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
