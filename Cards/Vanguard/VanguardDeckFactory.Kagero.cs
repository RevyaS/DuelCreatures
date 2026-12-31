using ArC.CardGames.Vanguard;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

public static partial class VanguardDeckFactory
{
    public static VanguardDeckBuilder Kagero_TD02 => VanguardDeckBuilder.Create()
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

    public static VanguardDeckBuilder Kagero_BT01_Overlord => VanguardDeckBuilder.Create()
        // G0
        .AddCards(Kagero.DemonicDragonMageRakshasa, 4)
        .AddCards(Kagero.DragonMonkGenjo, 4)
        .AddCards(Kagero.LizardSoldierGanlu, 4)
        .AddCards(Kagero.DragonDancerMonica, 4)
        // G1
        .AddCards(Kagero.WyvernGuardBarri, 4)
        .AddCards(Kagero.FlameOfHopeAermo, 2)
        .AddCards(Kagero.DragonMonkGojo, 3)
        .AddCards(Kagero.EmbodimentOfArmorBahr, 4)

        // G2
        .AddCards(Kagero.WyvernStrikeTejas, 4)
        .AddCards(Kagero.BerserkDragon, 4)
        .AddCards(Kagero.DragonKnightNehalem, 4)
        
        // G3
        .AddCards(Kagero.DragonMonkGoku, 4)
        .AddCards(Kagero.DragonicOverlord, 4)

        .SetStartingVanguard(Kagero.LizardSoldierConroe);

    public static VanguardDeckBuilder Kagero_BT01_Aleph => VanguardDeckBuilder.Create()
        // G0
        .AddCards(Kagero.DemonicDragonMageRakshasa, 4)
        .AddCards(Kagero.DragonMonkGenjo, 4)
        .AddCards(Kagero.EmbodimentOfSpearTahr, 3)
        .AddCards(Kagero.DragonDancerMonica, 4)
        // G1
        .AddCards(Kagero.WyvernGuardBarri, 4)
        .AddCards(Kagero.FlameOfHopeAermo, 2)
        .AddCards(Kagero.DragonMonkGojo, 3)
        .AddCards(Kagero.EmbodimentOfArmorBahr, 4)

        // G2
        .AddCards(Kagero.WyvernStrikeTejas, 4)
        .AddCards(Kagero.DragonKnightAleph, 4)
        .AddCards(Kagero.DragonKnightNehalem, 4)
        
        // G3
        .AddCards(Kagero.EmbodimentOfVictoryAleph, 4)
        .AddCards(Kagero.VortexDragon, 2)
        .AddCards(Kagero.DragonicOverlord, 3)

        .SetStartingVanguard(Kagero.EmbodimentOfSpearTahr);
}