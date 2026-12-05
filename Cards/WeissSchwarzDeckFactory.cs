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
}