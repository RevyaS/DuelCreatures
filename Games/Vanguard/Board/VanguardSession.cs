using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Debugging;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

public enum OpponentType
{
    RULE_BOT_ROYAL_PALADIN_TRIAL_DECK,
    RULE_BOT_KAGERO_TRIAL_DECK,
    RULE_BOT_OTT_TRIAL_DECK,
    RULE_BOT_NOVA_GRAPPLER_TRIAL_DECK,
    AI
}

/// <summary>A Vanguard game against a trial deck bot or the AI (see GameSessionScreen).</summary>
public partial class VanguardSession : GameSessionScreen<VanguardGameSession, VanguardServices, VanguardPlayArea, VanguardBoardView, VanguardInputProvider, VanguardCard>
{
    OpponentType Opponent;
    VanguardDeckBuilder PlayerDeck = null!;

    public void Initialize(VanguardDeckBuilder playerDeck, OpponentType opponent)
    {
        PlayerDeck = playerDeck;
        Opponent = opponent;
    }

    protected override SessionSetup<VanguardGameSession, VanguardServices> Build(Func<VanguardServices, IPlayerInput> player)
    {
        VanguardPlayerProfile opponentProfile = Opponent switch
        {
            OpponentType.RULE_BOT_ROYAL_PALADIN_TRIAL_DECK => new(RoyalPaladinTrialDeckBot.Deck),
            OpponentType.RULE_BOT_KAGERO_TRIAL_DECK => new(KageroTrialDeckBot.Deck),
            OpponentType.RULE_BOT_OTT_TRIAL_DECK => new(OracleThinkTankTrialDeckBot.Deck),
            OpponentType.RULE_BOT_NOVA_GRAPPLER_TRIAL_DECK => new(NovaGrapplerTrialDeckBot.Deck),
            OpponentType.AI => new(VanguardDeckFactory.RoyalPaladinTrialDeck),
            _ => throw new NotSupportedException("Invalid Opponent")
        };
        return new VanguardSessionBuilder()
            .Player1(new(PlayerDeck), player)
            .Player2(opponentProfile, services => VanguardOpponents.Create(Opponent, Difficulty, services))
            .WithLogger(new GodotLogger { Enabled = true })
            .Build();
    }

    // A lost game's tickets count the damage dealt to the opponent
    protected override int DamageDealt(VanguardGameSession session, VanguardServices services) => services.DataQuery.GetPlayerDamage(session.Game.Player2);

    protected override void PlayNextGame() => GUIManager.Get(this).PlayVanguardGame(SessionHelper.CopyDeck(PlayerDeck), SessionHelper.SelectRandomOpponent());

    protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() => DataManager.Get(this).Decks.Choices()
        .Select(deck => new ChoiceDialog.Choice(deck.Label, () => GUIManager.Get(this).PlayVanguardGame(deck.Build(), SessionHelper.SelectRandomOpponent()), !deck.Playable));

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
