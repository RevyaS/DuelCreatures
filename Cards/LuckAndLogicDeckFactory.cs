using ArC.CardGames.LuckAndLogic;

public static class LuckAndLogicDeckFactory
{
    public static LuckAndLogicDeckBuilder BloomLogic_HTD01 => LuckAndLogicDeckBuilder.Create()
        // My Logicalist
        .SetMyLogicalist(BloomLogicCards.LionesYelistratova)

        // Main deck
        .AddCard(BloomLogicCards.PrincessOfTheGarden, 2)
        .AddCard(BloomLogicCards.NaiveTwinFangs, 2)
        .AddCard(BloomLogicCards.HighSpeedDash, 3)
        .AddCard(BloomLogicCards.TrueAbilityOfTheThorns, 3)
        .AddCard(BloomLogicCards.TranceOfReunion, 3)
        .AddCard(BloomLogicCards.TranceSuccess, 3)
        .AddCard(BloomLogicCards.MovingEncounter, 3)
        .AddCard(BloomLogicCards.UnexpectedAccident, 3)
        .AddCard(BloomLogicCards.DelayedSchoolDebut, 4)
        .AddCard(BloomLogicCards.WaffleOfTheFeather, 4)
        .AddCard(BloomLogicCards.PromiseFromHerYouth, 4)
        .AddCard(BloomLogicCards.RosaOfTheFlowerLips, 4)
        .AddCard(BloomLogicCards.GateAccess, 2)
        .AddCard(BloomLogicCards.FirstBathInAWhile, 2)
        .AddCard(BloomLogicCards.CelebrateRose, 4)
        .AddCard(BloomLogicCards.CutieStriker, 4)

        // Gates
        .AddGate(BloomLogicCards.PillariAcademyDaytime, 2)
        .AddGate(BloomLogicCards.Classroom, 2)
        .AddGate(BloomLogicCards.OpenAirBath, 2)
        .AddGate(BloomLogicCards.Terrace, 2)
        .AddGate(BloomLogicCards.CovenantUtility, 2);

    public static LuckAndLogicDeckBuilder AngelLogic_HTD02 => LuckAndLogicDeckBuilder.Create()
        // My Logicalist
        .SetMyLogicalist(AngelLogicCards.NinaAlexandrovna)

        // Main deck
        .AddCard(AngelLogicCards.HeavensArrow, 2)
        .AddCard(AngelLogicCards.DignifiedKnight, 2)
        .AddCard(AngelLogicCards.GracefulRondo, 3)
        .AddCard(AngelLogicCards.ShieldOfTheDaybreakLight, 3)
        .AddCard(AngelLogicCards.StandToFace, 3)
        .AddCard(AngelLogicCards.StartOfCombat, 3)
        .AddCard(AngelLogicCards.TransferStudent, 3)
        .AddCard(AngelLogicCards.SecretBetweenTheTwo, 3)
        .AddCard(AngelLogicCards.ModelAnswer, 4)
        .AddCard(AngelLogicCards.TimidCupid, 4)
        .AddCard(AngelLogicCards.FiringAmor, 4)
        .AddCard(AngelLogicCards.PridefulArchangel, 4)
        .AddCard(AngelLogicCards.RescueAfterRampaging, 2)
        .AddCard(AngelLogicCards.HairballMagic, 2)
        .AddCard(AngelLogicCards.PleaseMarryMe, 4)
        .AddCard(AngelLogicCards.GenesicFente, 4)

        // Gates
        .AddGate(AngelLogicCards.PillariAcademyNighttime, 2)
        .AddGate(AngelLogicCards.PathToSchool, 2)
        .AddGate(AngelLogicCards.Shrine, 2)
        .AddGate(AngelLogicCards.ShirakabaDorm, 2)
        .AddGate(AngelLogicCards.Arena, 2);
}
