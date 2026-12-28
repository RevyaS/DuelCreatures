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

/// <summary>
/// The G zone on the real board: striding on the swipe-up picker, the heart in the details, the G unit face up in the G zone after the
/// turn, and a G guardian called on the guard screen for a heal trigger.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardStrideTests : ComponentTestBase
{
    const int MostFrames = 3000;

    sealed record Game(VanguardInputProvider Provider, VanguardGameSession Session, VanguardPlayArea You);

    private static async Task Fast(Func<Task> test)
    {
        Engine.TimeScale = 4;
        try
        {
            await test();
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }

    // Both vanguards grade 3, with these cards in your G zone and your hand holding only hand
    private async Task<Game> Start<TPhase>(bool yourTurn, VanguardGZoneCard[] gZone, params VanguardCard[] hand)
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
        await editor.Put(RoyalPaladin.KingOfKnightsAlfred, you.Vanguard);
        await editor.Put(Kagero.DragonicOverlord, session.Game.Board.Player2Area.Vanguard);
        await editor.Put(gZone, you.GZone);
        foreach(var card in you.Hand.Cards.ToList()) await editor.Remove(card);
        await editor.Put(hand, you.Hand);
        while(session.CurrentPhase is not TPhase || session.IsPlayerTurn(session.Game.Player1) != yourTurn) session.NextPhase();
        provider.Show(session, BoardSleeves.Defaults<VanguardCard>());
        await LaidOut();
        return new(provider, session, you);
    }

    [TestCase(Timeout = 60000)]
    public async Task StridesThenReturnsFaceUp() => await Fast(Stride);

    private async Task Stride()
    {
        var gUnit = RoyalPaladin.ShroudedDivineKnightGablade;
        var (grade1, grade2) = (RoyalPaladin.LittleSageMarron, RoyalPaladin.BlasterBlade);
        var (provider, session, you) = await Start<RidePhase>(true, [ gUnit, RoyalPaladin.ShroudedDivineKnightGablade ], grade1, grade2);
        var heart = you.Vanguard.Card!;
        var phase = session.ExecutePhase();

        var picker = provider.GetNode<SwipeUpPicker>("%SwipeUp");
        await Until(() => picker.Visible || phase.IsCompleted, "the stride is asked about");
        await LaidOut();
        Same(1, picker.GetNode<SelectionGrid>("%Row").Items.Count, "copies of the G unit offered");
        picker.GetNode<DropArea>("%PickArea").DropCard(picker.Descendants<Card>().First(card => card.CurrentCard is VanguardGUnitCard));

        var discard = provider.GetNode<CardSelectView>("%CardSelect");
        await Until(() => discard.Visible, "the cost is asked for");
        await LaidOut();
        await Pick(discard, grade1);
        Check(Ok(discard).Disabled, "a grade 1 alone pays for a stride");
        await Pick(discard, grade2);
        Ok(discard).EmitSignal(BaseButton.SignalName.Pressed);
        await phase;
        await provider.Presenter.WhenIdle();
        await LaidOut();

        Check(you.Vanguard.Card is VanguardGUnitCard, "no G unit on the vanguard circle");
        var circle = provider.InputBoard.ViewOf(you.Vanguard);
        Check(circle.Displayed.Top?.Card is VanguardGUnitCard, "the circle doesn't show the G unit");

        // The heart is in the details' second tab
        await Tap(((Control)circle).GetGlobalRect().GetCenter());
        var details = provider.CardDetails.Details;
        var tabs = details.GetNode<CardDetailTabs>("%Tabs");
        Check(provider.CardDetails.Visible && tabs.IsVisibleInTree(), "no tabs for a G unit with a heart");
        Check(details.Current?.Card is VanguardGUnitCard, "the G unit isn't shown first");
        await Tap(tabs.GetChild<Button>(1).GetGlobalRect().GetCenter());
        Check(heart.IsSame(details.Current?.Card), $"the heart's tab shows {details.Current?.Card.Name}");
        provider.CardDetails.Hide();

        while(session.CurrentPhase is not EndPhase) session.NextPhase();
        await session.ExecutePhase();
        await provider.Presenter.WhenIdle();
        Check(heart.IsSame(you.Vanguard.Card), "the heart isn't the vanguard again");
        var pile = provider.InputBoard.ViewOf(you.GZone);
        Check(pile.Displayed.Top is { Card: VanguardGUnitCard, IsFaceUp: true }, "the G zone doesn't show the G unit face up");
        foreach(var zone in new ICardSpace[] { you.GZone, you.Vanguard })
        {
            Check(ZoneDesync.Describe(provider.InputBoard.ViewOf(zone)) is null, ZoneDesync.Describe(provider.InputBoard.ViewOf(zone)) ?? "");
        }

        // The used one is dark in the list, the other isn't
        await Tap(((Control)pile).GetGlobalRect().GetCenter());
        var listed = provider.CardListComponent.ShownCards;
        Same(2, listed.Count, "G units listed");
        Same(1, listed.Count(card => card.GetParent<Control>().Modulate != Colors.White), "used G units darkened");
        Same("G Zone", provider.CardListComponent.GetNode<CardListPanel>("%CardListPanel").GetNode<Label>("%Title").Text, "the list's title");
    }

    [TestCase(Timeout = 60000)]
    public async Task CancelDoesNotStride() => await Fast(Decline);

    private async Task Decline()
    {
        var (provider, session, you) = await Start<RidePhase>(true, [ RoyalPaladin.ShroudedDivineKnightGablade ], RoyalPaladin.LittleSageMarron, RoyalPaladin.BlasterBlade);
        var phase = session.ExecutePhase();
        var picker = provider.GetNode<SwipeUpPicker>("%SwipeUp");
        await Until(() => picker.Visible || phase.IsCompleted, "the stride is asked about");
        picker.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Cancel").EmitSignal(BaseButton.SignalName.Pressed);
        await phase;
        Check(you.Vanguard.Card is not VanguardGUnitCard && you.Hand.Count == 2, "it strode after Cancel");
    }

    [TestCase(Timeout = 60000)]
    public async Task AGGuardianTakesAHealFromTheHand() => await Fast(GuardWithAGGuardian);

    private async Task GuardWithAGGuardian()
    {
        var guardian = Kagero.SupremeHeavenlyEmperorDragonAdvanceGuardDragon;
        var heal = RoyalPaladin.YggdrasilMaidenElaine;
        var (provider, session, you) = await Start<VanguardAttackPhase>(false, [ guardian ], heal, RoyalPaladin.LittleSageMarron);
        var over = false;
        session.EventBus.Subscribe<Battle>(_ => over = true);
        var phase = session.ExecutePhase();
        var view = provider.GetNode<VanguardGuardView>("%GuardView");
        await Until(() => view.Visible || phase.IsCompleted, "the guard screen opens");
        await LaidOut();

        await Pick(view, guardian);
        Check(!Ok(view).Disabled, "a G guardian with a heal to discard can't guard");
        // The only heal can't both guard and be discarded
        await Pick(view, heal);
        Check(Ok(view).Disabled, "the only heal guards and is discarded");
        await Pick(view, heal);
        Ok(view).EmitSignal(BaseButton.SignalName.Pressed);

        await Until(() => over || phase.IsFaulted, "the battle ends");
        if(phase.IsFaulted) await phase;
        Check(you.DropZone.Contains(heal), "the heal wasn't discarded");
        Check(you.GZone.Contains(guardian) && guardian.IsFaceUp, "the G guardian isn't face up in the G zone");
    }

    // All six damage fit under the G zone, on both sides of the board
    [TestCase(Timeout = 60000)]
    public async Task TheDamageFitsUnderTheGZone() => await Fast(FillTheDamage);

    private async Task FillTheDamage()
    {
        var (provider, session, you) = await Start<RidePhase>(true, [ RoyalPaladin.ShroudedDivineKnightGablade ]);
        var editor = new BoardEditor(session.Game.Board);
        foreach(var area in new[] { you, session.Game.Board.Player2Area })
        {
            await editor.Put(Enumerable.Range(0, 5).Select(_ => RoyalPaladin.BlasterBlade).ToList(), area.DamageZone);
            await provider.Presenter.WhenIdle();
            await LaidOut();
            var (pile, damage) = ((Control)provider.InputBoard.ViewOf(area.GZone), (Control)provider.InputBoard.ViewOf(area.DamageZone));
            var play = provider.Board.GetNode<Control>(area.IsSame(you) ? "%Player1Area" : "%Player2Area");
            Apart(pile, damage, 1);
            var bounds = new Rect2(play.GetGlobalTransform() * Vector2.Zero, Vector2.Zero).Expand(play.GetGlobalTransform() * play.Size).Grow(1);
            Check(Outline(pile).Concat(Outline(damage)).All(bounds.HasPoint), $"the G zone or the damage leaves the play area {bounds}: {string.Join(", ", Outline(damage))}");
        }
    }

    private static Button Ok(InputView view) => view.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");

    private async Task Pick(InputView view, CardBase card)
        => await Tap(view.GetNode<SelectionGrid>("%Grid").Items.Single(item => item.Card.IsSame(card)).GetGlobalRect().GetCenter());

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
