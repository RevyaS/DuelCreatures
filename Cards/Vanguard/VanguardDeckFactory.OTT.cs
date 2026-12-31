using ArC.CardGames.Vanguard;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

public static partial class VanguardDeckFactory
{
    public static VanguardDeckBuilder OTT_TD04 => VanguardDeckBuilder.Create()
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

    public static VanguardDeckBuilder OTT_BT01_Amaterasu => VanguardDeckBuilder.Create()
        .SetStartingVanguard(OracleThinkTank.LozengeMagus)
        .AddCards(OracleThinkTank.LozengeMagus, 3)
        .AddCards(OracleThinkTank.VictoryMaker, 4)
        .AddCards(OracleThinkTank.DreamEater, 4)
        .AddCards(OracleThinkTank.OracleGuardianNike, 4)
        
        // G1
        .AddCards(OracleThinkTank.BattleSisterMocha, 4)
        .AddCards(OracleThinkTank.BattleSisterChocolat, 4)
        .AddCards(OracleThinkTank.DarkCat, 2)
        .AddCards(OracleThinkTank.OracleGuardianGemini, 3)
        
        // G2
        .AddCards(OracleThinkTank.BattleSisterMocha, 4)
        .AddCards(OracleThinkTank.MaidenOfLibra, 4)
        .AddCards(OracleThinkTank.OracleGuardianWiseman, 4)

        // G3
        .AddCards(OracleThinkTank.CEOAmaterasu, 4)
        .AddCards(OracleThinkTank.GoddessOfFlowDivinationSakuya, 2)
        .AddCards(OracleThinkTank.OracleGuardianApollon, 3);
}