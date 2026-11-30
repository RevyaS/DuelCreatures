using ArC.CardGames.Vanguard;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

public static class VanguardDeckFactory
{
    public static VanguardDeckBuilder RoyalPaladinTrialDeck => VanguardDeckBuilder.Create()
        .AddCards(RoyalPaladin.Flogal, 4)
        .AddCards(RoyalPaladin.WeaponsDealerGovannon, 4)
        .AddCards(RoyalPaladin.YggdrasilMaidenElaine, 4)
        .AddCards(RoyalPaladin.BringerOfGoodLuckEpona, 4)
        .AddCards(RoyalPaladin.KnightOfRoseMorgana, 4)
        .AddCards(RoyalPaladin.StarlightUnicorn, 4)
        .AddCards(RoyalPaladin.Wingal, 2)
        .AddCards(RoyalPaladin.LittleSageMarron, 4)
        // G2
        .AddCards(RoyalPaladin.CovenantKnightRandolf, 4)
        .AddCards(RoyalPaladin.KnightOfTheHarpTristan, 3)
        .AddCards(RoyalPaladin.BlasterBlade, 1)
        .AddCards(RoyalPaladin.KnightOfSilenceGallatin, 4)
        .AddCards(RoyalPaladin.SolitaryKnightGancelot, 2)
        .AddCards(RoyalPaladin.KnightOfConvictionBors, 1)
        .AddCards(RoyalPaladin.CrimsonButterflyBrigitte, 4)
        .SetStartingVanguard(RoyalPaladin.StardustTrumpeteer);

    public static VanguardDeckBuilder KageroTrialDeck => VanguardDeckBuilder.Create()
        // G0
        .AddCards(Kagero.DemonicDragonMageRakshasa, 4)
        .AddCards(Kagero.DragonMonkGenjo, 4)
        .AddCards(Kagero.LizardSoldierGanlu, 4)
        .AddCards(Kagero.DragonDancerMonica, 4)
        // G1
        .AddCards(Kagero.WyvernStrikeJarran, 2)
        .AddCards(Kagero.DemonicDragonMadonnaJoka, 2)
        .AddCards(Kagero.FlameOfHopeAermo, 4)
        .AddCards(Kagero.DragonMonkGojo, 2)
        .AddCards(Kagero.EmbodimentOfArmorBahr, 4)
        .AddCards(Kagero.WyvernStrikeTejas, 4)
        .AddCards(Kagero.BerserkDragon, 4)
        .AddCards(Kagero.DragonKnightNehalem, 4)
        .AddCards(Kagero.DemonicDragonBerserkerYaksha, 4)
        .AddCards(Kagero.DragonMonkGoku, 1)
        .AddCards(Kagero.DragonicOverlord, 2)
        .SetStartingVanguard(Kagero.LizardRunnerUndeux);

    public static VanguardDeckBuilder OTTTrialDeck => VanguardDeckBuilder.Create()
        .SetStartingVanguard(OracleThinkTank.LozengeMagus)
        .AddCards(OracleThinkTank.LozengeMagus, 3)
        .AddCards(OracleThinkTank.VictoryMaker, 4)
        .AddCards(OracleThinkTank.DreamEater, 4)
        .AddCards(OracleThinkTank.OracleGuardianNike, 4)
        
        // G1
        .AddCards(OracleThinkTank.LuckBird, 3)
        .AddCards(OracleThinkTank.BattleSisterMaple, 2)
        .AddCards(OracleThinkTank.WeatherGirlMilk, 4)
        .AddCards(OracleThinkTank.DarkCat, 4)
        .AddCards(OracleThinkTank.OracleGuardianGemini, 4)
        
        // G2
        .AddCards(OracleThinkTank.SwordDancerAngel, 2)
        .AddCards(OracleThinkTank.SecurityGuardian, 4)
        .AddCards(OracleThinkTank.OracleGuardianWiseman, 4)

        // G3
        .AddCards(OracleThinkTank.MeteorBreakWizard, 2)
        .AddCards(OracleThinkTank.GoddessOfFlowDivinationSakuya, 1)
        .AddCards(OracleThinkTank.OracleGuardianApollon, 4);

    public static VanguardDeckBuilder NovaGrapplerTrialDeck => VanguardDeckBuilder.Create()
        .SetStartingVanguard(NovaGrappler.BattleRaizer)
        .AddCards(NovaGrappler.BattleRaizer, 3)
        .AddCards(NovaGrappler.RingGirlClara, 4)
        .AddCards(NovaGrappler.CannonBall, 4)
        .AddCards(NovaGrappler.ShiningLady, 4)
        // G1
        .AddCards(NovaGrappler.BatteringMinotaur, 2)
        .AddCards(NovaGrappler.QueenOfHeart, 3)
        .AddCards(NovaGrappler.ScreaminAndDancinAnnouncerShout, 4)
        .AddCards(NovaGrappler.OasisGirl, 4)
        .AddCards(NovaGrappler.ToughBoy, 4)

        // G2
        .AddCards(NovaGrappler.NGMPrototype, 4)
        .AddCards(NovaGrappler.SuperElectromagneticLifeformStorm, 2)
        .AddCards(NovaGrappler.KingOfSword, 4)

        // G3
        .AddCards(NovaGrappler.MrInvincible, 4)
        .AddCards(NovaGrappler.DeathMetalDroid, 2)
        .AddCards(NovaGrappler.GoldRutile, 1);
}