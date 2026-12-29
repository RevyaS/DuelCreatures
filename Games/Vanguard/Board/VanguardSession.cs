using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Debugging;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

/// <summary>A Vanguard game against a trial deck bot or the AI (see GameSessionScreen).</summary>
public partial class VanguardSession : GameSessionScreen<VanguardGameSession, VanguardPlayArea, VanguardBoardView, VanguardInputProvider>
{
    VanguardOpponentType Opponent;
    VanguardDeckBuilder PlayerDeck = null!;
    // Of the game Build made
    VanguardServices Services = null!;

    public void Initialize(VanguardDeckBuilder playerDeck, VanguardOpponentType opponent)
    {
        PlayerDeck = playerDeck;
        Opponent = opponent;
    }

    protected override VanguardGameSession Build(IPlayerInput player)
    {
        (var session, Services) = new VanguardSessionBuilder()
            .Player1(new(PlayerDeck), _ => player)
            .Player2(VanguardOpponents.ProfileOf(Opponent), services => VanguardOpponents.Create(Opponent, Difficulty, services))
            .WithLogger(new GodotLogger { Enabled = true })
            .Build();
        return session;
    }

    protected override BoardSleeves SleevesFrom(PlayerSleeves sleeves) => sleeves.ForBoard<VanguardCard>();

    // A lost game's tickets count the damage dealt to the opponent
    protected override int DamageDealt(VanguardGameSession session) => Services.DataQuery.GetPlayerDamage(session.Game.Player2);

    protected override void PlayNextGame() => GUIManager.Get(this).PlayVanguardGame(CopyOf(PlayerDeck), VanguardOpponents.Random());

    // Fresh copies of the deck's cards, so the next game doesn't reuse this one's card instances (and their state)
    private static VanguardDeckBuilder CopyOf(VanguardDeckBuilder deck)
    {
        var copy = VanguardDeckBuilder.Create().For(deck.PlayedIn).SetStartingVanguard(deck.StartingVanguard with { });
        foreach(var card in deck.MainDeck.GetCards().Concat(deck.GZone.GetCards())) copy.AddCards((VanguardCard)card);
        return copy;
    }

    protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() => DataManager.Get(this).Decks.Choices(DataManager.Get(this).Decks.Vanguard)
        .Select(deck => new ChoiceDialog.Choice(deck.Label, () => GUIManager.Get(this).PlayVanguardGame(deck.Build(), VanguardOpponents.Random()), !deck.Playable, deck.Icon));

    // A test position: uncomment to set one up. BoardEditor also works in the middle of a game: the board shows each change, no skill triggers
    protected override async Task OnGameStarted(VanguardGameSession session)
    {
            #region DEBUG
            var debug = new BoardEditor(session.Game.Board);
            var (player1, player2) = (session.Game.Board.Player1Area, session.Game.Board.Player2Area);

            // await debug.Put(RoyalPaladin.KingOfKnightsAlfred, player1.Vanguard);
    
            // await debug.Put([
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            //     RoyalPaladin.ArdentJewelKnightPolli,
            // ], player1.Deck);
            // await debug.Put(NovaGrappler.KingOfSword, player1.Vanguard);
            // await debug.Put(NovaGrappler.MrInvincible, player1.Hand);
            // await debug.Put(NovaGrappler.MrInvincible, player1.Hand);
            // await debug.Put(NovaGrappler.NGMPrototype, player1.FrontLeft);
            // await debug.Put(NovaGrappler.NGMPrototype, player1.FrontRight);
            // await debug.Put(RoyalPaladin.KnightOfRoseMorgana, player1.FrontRight);
            // await debug.Put(RoyalPaladin.KnightOfTheHarpTristan, player2.Vanguard);
            // await debug.Put(RoyalPaladin.LittleSageMarron, player2.BackLeft);
            // await debug.Put(RoyalPaladin.LittleSageMarron, player2.BackRight);
            // await debug.Put(RoyalPaladin.KnightOfTheHarpTristan, player2.FrontRight);
    
            // await debug.Put([
            //     RoyalPaladin.BlasterBlade
            // ], player1.Soul);
            // await debug.Put([
            //     RoyalPaladin.BlasterBlade,
            // ], player1.DamageZone);
            // await debug.Put(Kagero.BerserkDragon, player1.DamageZone);
            // await debug.Put(Kagero.BerserkDragon, player1.DamageZone);
            // await debug.Put(Kagero.BerserkDragon, player1.DamageZone);
            // await debug.Put(Kagero.BerserkDragon, player1.DamageZone);
            // await debug.Put(Kagero.BerserkDragon, player2.DamageZone);
            // await debug.Put(Kagero.BerserkDragon, player2.DamageZone);
            // await debug.Put(Kagero.BerserkDragon, player2.DamageZone);
            // await debug.Put(Kagero.BerserkDragon, player2.DamageZone);
            // await debug.Put(Kagero.BerserkDragon, player1.Hand);
            // await debug.Put(Kagero.WyvernStrikeTejas, player1.Hand);
            // await debug.Put(Kagero.DemonicDragonMadonnaJoka, player1.Hand);
            // await debug.Put(RoyalPaladin.Wingal, player1.Hand);
            // await debug.Put(RoyalPaladin.KnightOfSilenceGallatin, player2.FrontLeft);
            await Task.CompletedTask;
            #endregion
    }
}
