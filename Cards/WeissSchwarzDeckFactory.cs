using ArC.CardGames.WeissSchwarz;
using static ArC.CardGames.WeissSchwarz.WeissSchwarzCardFactory;

public static class WeissSchwarzDeckFactory
{
    public static WeissSchwarzDeckBuilder NIKKETrialDeck => WeissSchwarzDeckBuilder.Create()
        .AddCard(NIKKE.AKMissilePrivaty, 2)
        .AddCard(NIKKE.PinpointMissileAnisu, 2)
        .AddCard(NIKKE.CoinRushPosterGirlBlanc, 2)
        .AddCard(NIKKE.HistoricWorkerYulha, 2)
        .AddCard(NIKKE.LoveReturnedAdmi, 2)
        .AddCard(NIKKE.CoinRushPosterGirlNoir, 2)
        .AddCard(NIKKE.HolyPrayerRapunzel, 2)
        .AddCard(NIKKE.HonedSwordSkillsScarlet, 2)
        .AddCard(NIKKE.PuritanicalPilgrimSnowWhite, 2)
        .AddCard(NIKKE.AltruismEmma, 2)
        .AddCard(NIKKE.AngelicSmileDorothy, 4)
        .AddCard(NIKKE.TurningTheTideEunha, 2)
        .AddCard(NIKKE.FangOnTheBattleFieldRedHood, 2)
        .AddCard(NIKKE.SnowQueenLudmilla, 2)
        .AddCard(NIKKE.ToElysiumAlice, 2)
        .AddCard(NIKKE.JustifiableDefenseVesti, 2)
        .AddCard(NIKKE.MultiWarheadMissileRapi, 2)
        .AddCard(NIKKE.FirepowerEverythingNeon, 2)
        .AddCard(NIKKE.TheLightReflectedInHerEyes, 2)
        .AddCard(NIKKE.NewWorldModania, 2)
        .AddCard(NIKKE.NoCallerId, 4)
        .AddCard(NIKKE.WingsOfParadise, 4);

    public static WeissSchwarzDeckBuilder BrownDust2TrialDeck => WeissSchwarzDeckBuilder.Create()
        .AddCard(BrownDust2.ThornOfTheDesertRubia, 2)
        .AddCard(BrownDust2.TopIdolHelena, 2)
        .AddCard(BrownDust2.WhiteCatRou, 4)
        .AddCard(BrownDust2.ApostleMorpeah, 4)
        .AddCard(BrownDust2.DimensionWitchEclipse, 2)
        .AddCard(BrownDust2.IronMonarchWilhelmina, 2)
        .AddCard(BrownDust2.DesertFlowerSylvia, 2)
        .AddCard(BrownDust2.TheLapisWitchScheherazade, 4)
        .AddCard(BrownDust2.TheCurseCelia, 4)
        .AddCard(BrownDust2.FallenWingsOlivier, 4)
        .AddCard(BrownDust2.TheGluttonousRefithea, 2)
        .AddCard(BrownDust2.RobinHoodZenith, 2)
        .AddCard(BrownDust2.SnowWhiteVentana, 2)
        .AddCard(BrownDust2.KnightOfBloodJustia, 4)
        .AddCard(BrownDust2.LabyrinthGatekeeperNebris, 2)
        .AddCard(BrownDust2.VanquishingEvilIsMyMission, 4)
        .AddCard(BrownDust2.LapisWaterMagic, 4);
}
