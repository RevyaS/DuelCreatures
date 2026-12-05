using ArC.CardGames.Hololive;
using static ArC.CardGames.Hololive.HololiveCardsFactory;

public static class HololiveDeckFactory
{
    public static HololiveDeckBuilder TodorokiHajime_SD05 => HololiveDeckBuilder.Create()
        // Oshi
        .SetOshi(Members.TodorokiHajime.TodorokiHajime_HSDO5_001)

        // Members
        .AddMembers(Members.TodorokiHajime.TodorokiHajime_HSDO5_002, 6)
        .AddMembers(Members.TodorokiHajime.TodorokiHajime_HSDO5_003, 4)
        .AddMembers(Members.TodorokiHajime.TodorokiHajime_HSDO5_004, 2)
        .AddMembers(Members.TodorokiHajime.TodorokiHajime_HSDO5_005, 4)
        .AddMembers(Members.TodorokiHajime.TodorokiHajime_HSDO5_006, 4)
        .AddMembers(Members.TodorokiHajime.TodorokiHajime_HSDO5_007, 2)
        .AddMembers(Members.TodorokiHajime.TodorokiHajime_HSDO5_008, 2)
        .AddMembers(Members.TodorokiHajime.TodorokiHajime_HSDO5_009, 2)

        .AddMembers(Members.JuufuuteiRaden.JuufuuteiRaden_HSDO5_010, 2)
        .AddMembers(Members.IchijouRirika.IchijouRirika_HSDO5_011, 2)
        .AddMembers(Members.HiodoshiAo.HiodoshiAo_HSDO5_012, 2)
        .AddMembers(Members.OtonoseKanade.OtonoseKanade_HSDO5_013, 2)

        // Supports
        .AddSupports(Supports.ReGLOSS, 4)
        .AddSupports(Supports.Banpen, 2)
        .AddSupports(Supports.HarusakiNodoka, 4)
        .AddSupports(Supports.ManagerChan, 2)
        .AddSupports(Supports.NormalPC, 2)
        .AddSupports(Supports.SoThatMakesYouMyEnemy, 2)

        // Cheers
        .AddCheers(Cheers.White.HY01_001, 20);

    private static HololiveDeckBuilder TokinoSoraAZKi_SD01 => HololiveDeckBuilder.Create()
        // Members
        .AddMembers(Members.TokinoSora.TokinoSora_HSDO1_021, 4)
        .AddMembers(Members.TokinoSora.TokinoSora_HSDO1_004, 3)
        .AddMembers(Members.TokinoSora.TokinoSora_HSDO1_005, 3)
        .AddMembers(Members.TokinoSora.TokinoSora_HSDO1_006, 2)

        .AddMembers(Members.IRyS.IRyS_HSDO1_007, 2)

        .AddMembers(Members.AZKi.AZKi_HBP01_044, 4)
        .AddMembers(Members.AZKi.AZKi_HSDO1_009, 3)
        .AddMembers(Members.AZKi.AZKi_HSDO1_010, 3)
        .AddMembers(Members.AZKi.AZKi_HSDO1_011, 2)
        
        .AddMembers(Members.AiraniIofifteen.AiraniIofifteen_HSDO1_012, 2)
        .AddMembers(Members.SorAZ.SorAZ_HSDO1_013, 2)
        .AddMembers(Members.AmaneKanata.AmaneKanata_HSDO1_014, 2)
        .AddMembers(Members.HakuiKoyori.HakuiKoyori_HSDO1_015, 2)


        // Supports
        .AddSupports(Supports.HarusakiNodoka, 3)
        .AddSupports(Supports.ManagerChan, 3)
        .AddSupports(Supports.NormalPC, 2)
        .AddSupports(Supports.SubPC, 2)
        .AddSupports(Supports.AmazingPC, 2)
        .AddSupports(Supports.CircleOfHololiveListeners, 2)
        .AddSupports(Supports.FirstGravity, 2)

        // Cheers
        .AddCheers(Cheers.White.HY01_001, 10)
        .AddCheers(Cheers.Green.HY02_001, 10);


    public static HololiveDeckBuilder TokinoSora_SD01 => TokinoSoraAZKi_SD01
        // Oshi
        .SetOshi(Members.TokinoSora.TokinoSora_HSDO1_001);

    public static HololiveDeckBuilder AZKi_SD01 => TokinoSoraAZKi_SD01
        // Oshi
        .SetOshi(Members.AZKi.AZKi_HSDO1_002);
}