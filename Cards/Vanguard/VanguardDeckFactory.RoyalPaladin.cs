using ArC.CardGames.Vanguard;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

public static partial class VanguardDeckFactory
{
    public static VanguardDeckBuilder RoyalPaladin_TD01 => VanguardDeckBuilder.Create()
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

    public static VanguardDeckBuilder RoyalPaladin_BT01_Alfred => VanguardDeckBuilder.Create()
        .AddCards(RoyalPaladin.Flogal, 4)
        .AddCards(RoyalPaladin.WeaponsDealerGovannon, 4)
        .AddCards(RoyalPaladin.YggdrasilMaidenElaine, 4)
        .AddCards(RoyalPaladin.FutureKnightLlew, 4)
        // G1
        .AddCards(RoyalPaladin.FlashShieldIseult, 4)
        .AddCards(RoyalPaladin.LakeMaidenLien, 4)
        .AddCards(RoyalPaladin.Wingal, 2)
        .AddCards(RoyalPaladin.LittleSageMarron, 3)
        // G2
        .AddCards(RoyalPaladin.CovenantKnightRandolf, 4)
        .AddCards(RoyalPaladin.BlasterBlade, 4)
        .AddCards(RoyalPaladin.KnightOfSilenceGallatin, 4)
        // G3
        .AddCards(RoyalPaladin.KingOfKnightsAlfred, 4)
        .AddCards(RoyalPaladin.SolitaryKnightGancelot, 4)
        .SetStartingVanguard(RoyalPaladin.Barcgal);
}