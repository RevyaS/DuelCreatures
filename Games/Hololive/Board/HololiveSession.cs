using System;
using System.Collections.Generic;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using ArC.CardGames.Setup;

/// <summary>A Hololive game against the Todoroki Hajime starter deck bot (see GameSessionView).</summary>
public partial class HololiveSession : GameSessionView<HololiveGameSession, HololiveServices, HololivePlayArea, HololiveBoardView, HololiveInputProvider, HololiveCard>
{
    // Set by the main screen before the scene enters the tree; the default is for running the scene alone (F6)
    HololiveDeckBuilder playerDeck = HajimeStarterDeckBot.HajimeStarterDeck;

    public void Initialize(HololiveDeckBuilder playerDeck) => this.playerDeck = playerDeck;

    protected override SessionSetup<HololiveGameSession, HololiveServices> Build(Func<HololiveServices, IPlayerInput> player)
        => new HololiveSessionBuilder()
            .Player1(new(playerDeck), player)
            .Player2(HajimeStarterDeckBot.Profile(), services => new HajimeStarterDeckBot(services.Game.Player2, services.DataQuery, Difficulty))
            .WithLogger(new GodotLogger())
            .Build();

    protected override void PlayNextGame() => GUIManager.Get(this).PlayHololiveGame(HajimeStarterDeckBot.HajimeStarterDeck);

    protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() =>
    [
        new("Todoroki Hajime Starter Deck", () => GUIManager.Get(this).PlayHololiveGame(HajimeStarterDeckBot.HajimeStarterDeck), false),
    ];
}