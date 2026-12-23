using System;
using System.Collections.Generic;
using System.Linq;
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

    // A test position: uncomment to set one up
    protected override void OnGameStarted(VanguardGameSession session)
    {
            #region DEBUG
            // session.Game.Board.Player1Area.Vanguard.Assign(RoyalPaladin.KingOfKnightsAlfred);
    
            // session.Game.Board.Player1Area.Deck.AddCardsOnTop([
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
            // ]);
            // session.Game.Board.Player1Area.Vanguard.Assign(NovaGrappler.KingOfSword);
            // session.Game.Board.Player1Area.Hand.AddCard(NovaGrappler.MrInvincible);
            // session.Game.Board.Player1Area.Hand.AddCard(NovaGrappler.MrInvincible);
            // session.Game.Board.Player1Area.FrontLeft.Assign(NovaGrappler.NGMPrototype);
            // session.Game.Board.Player1Area.FrontRight.Assign(NovaGrappler.NGMPrototype);
            // session.Game.Board.Player1Area.FrontRight.Assign(RoyalPaladin.KnightOfRoseMorgana);
            // session.Game.Board.Player2Area.Vanguard.Assign(RoyalPaladin.KnightOfTheHarpTristan);
            // session.Game.Board.Player2Area.BackLeft.Assign(RoyalPaladin.LittleSageMarron);
            // session.Game.Board.Player2Area.BackRight.Assign(RoyalPaladin.LittleSageMarron);
            // session.Game.Board.Player2Area.FrontRight.Assign(RoyalPaladin.KnightOfTheHarpTristan);
    
            // session.Game.Board.Player1Area.Soul.AddCardsOnTop([
            //     RoyalPaladin.BlasterBlade
            // ]);
            // session.Game.Board.Player1Area.DamageZone.AddCardsOnTop([
            //     RoyalPaladin.SailorGuardianMichiru,
            //     RoyalPaladin.BlasterBlade,
            // ]);
            // session.Game.Board.Player1Area.DamageZone.AddCard(Kagero.BerserkDragon);
            // session.Game.Board.Player1Area.DamageZone.AddCard(Kagero.BerserkDragon);
            // session.Game.Board.Player1Area.DamageZone.AddCard(Kagero.BerserkDragon);
            // session.Game.Board.Player1Area.DamageZone.AddCard(Kagero.BerserkDragon);
            // session.Game.Board.Player2Area.DamageZone.AddCard(Kagero.BerserkDragon);
            // session.Game.Board.Player2Area.DamageZone.AddCard(Kagero.BerserkDragon);
            // session.Game.Board.Player2Area.DamageZone.AddCard(Kagero.BerserkDragon);
            // session.Game.Board.Player2Area.DamageZone.AddCard(Kagero.BerserkDragon);
            // session.Game.Board.Player1Area.Hand.AddCard(Kagero.BerserkDragon);
            // session.Game.Board.Player1Area.Hand.AddCard(Kagero.WyvernStrikeTejas);
            // session.Game.Board.Player1Area.Hand.AddCard(Kagero.DemonicDragonMadonnaJoka);
            // session.Game.Board.Player1Area.Hand.AddCard(RoyalPaladin.Wingal);
            // session.Game.Board.Player2Area.FrontLeft.Assign(RoyalPaladin.KnightOfSilenceGallatin);
            #endregion
    }
}
