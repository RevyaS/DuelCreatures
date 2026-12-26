using ArC.CardGames.NivelArena;

public static class NivelArenaDeckFactory
{
    public static NivelArenaDeckBuilder Heretic_ST03 => NivelArenaDeckBuilder.Create()
        // Leader
        .SetLeader(HereticCards.ModerniaLeader)

        // Units
        .AddCard(HereticCards.Delta, 3)
        .AddCard(HereticCards.Privaty, 2)
        .AddCard(HereticCards.Yuni, 3)
        .AddCard(HereticCards.Novel, 3)
        .AddCard(HereticCards.Sakura, 3)
        .AddCard(HereticCards.D, 3)
        .AddCard(HereticCards.Exia, 3)
        .AddCard(HereticCards.Maiden, 2)
        .AddCard(HereticCards.Rosanna, 2)
        .AddCard(HereticCards.Modernia, 2)

        // Skills
        .AddCard(HereticCards.SurpriseAttack, 3)
        .AddCard(HereticCards.Blackening, 3)
        .AddCard(HereticCards.SenseSharing, 2)
        .AddCard(HereticCards.BringItOn, 2)

        // Items
        .AddCard(HereticCards.KevlarVest, 2)
        .AddCard(HereticCards.RareMetalArmguard, 2);

    public static NivelArenaDeckBuilder MadeForYou_ST05 => NivelArenaDeckBuilder.Create()
        // Leader
        .SetLeader(MadeForYouCards.UnkindMaidLeader)

        // Units
        .AddCard(MadeForYouCards.Product08, 3)
        .AddCard(MadeForYouCards.Sugar, 3)
        .AddCard(MadeForYouCards.Frima, 3)
        .AddCard(MadeForYouCards.Maxwell, 3)
        .AddCard(MadeForYouCards.Crown, 2)
        .AddCard(MadeForYouCards.Soda, 3)
        .AddCard(MadeForYouCards.Liter, 2)
        .AddCard(MadeForYouCards.Drake, 2)
        .AddCard(MadeForYouCards.Centi, 2)
        .AddCard(MadeForYouCards.UnkindMaid, 2)

        // Skills
        .AddCard(MadeForYouCards.OnSiteReview, 2)
        .AddCard(MadeForYouCards.LiterBoost, 3)
        .AddCard(MadeForYouCards.OneForAll, 2)

        // Items
        .AddCard(MadeForYouCards.KevlarGaiter, 3)
        .AddCard(MadeForYouCards.RareMetalGauntlet, 2)
        .AddCard(MadeForYouCards.RareMetalGaiter, 3);
}
