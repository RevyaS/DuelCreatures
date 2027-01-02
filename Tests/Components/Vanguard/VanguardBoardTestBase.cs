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

/// <summary>What the tests of a Vanguard situation on the real board share: a game against a bot, from the phase and with the cards a test needs.</summary>
public abstract class VanguardBoardTestBase : ComponentTestBase
{
    const int MostFrames = 3000;

    protected sealed record Game(VanguardInputProvider Provider, VanguardGameSession Session, VanguardPlayArea You);

    protected static async Task Fast(Func<Task> test)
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
    protected async Task<Game> Start<TPhase>(bool yourTurn, VanguardGZoneCard[] gZone, params VanguardCard[] hand)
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

    protected static Button Ok(InputView view) => view.GetNode<PromptButtons>("%Buttons").GetNode<Button>("%Ok");

    protected async Task Pick(InputView view, CardBase card)
        => await Tap(view.GetNode<SelectionGrid>("%Grid").Items.Single(item => item.Card.IsSame(card)).GetGlobalRect().GetCenter());

    protected async Task Until(Func<bool> done, string what)
    {
        for(int i = 0; i < MostFrames; i++)
        {
            if(done()) return;
            await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Check(false, $"waited too long until {what}");
    }
}
