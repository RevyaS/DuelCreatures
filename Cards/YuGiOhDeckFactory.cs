using ArC.CardGames.YuGiOh;
using static ArC.CardGames.YuGiOh.Cards.YuGiOhCardsFactory;

public static class YuGiOhDeckFactory
{
    public static YuGiOhDeckBuilder ExosisterTacticalTryDeck => YuGiOhDeckBuilder.Create()
        // Monsters
        .AddCards(Exosisters.ExosisterMartha, 3)
        .AddCards(Exosisters.ExosisterElis, 3)
        .AddCards(Exosisters.ExosisterStella, 2)
        .AddCards(Exosisters.ExosisterSophia, 2)
        .AddCards(Exosisters.ExosisterIrene, 1)
        .AddCards(Spirits.Aratama, 2)
        .AddCards(Spirits.Sakitama, 2)

        // Spells
        .AddCards(Exosisters.ExosisterPax, 3)
        .AddCards(Exosisters.ExosisterArment, 1)
        .AddCards(Exosisters.ExosisterCarpedivem, 1)

        // Traps
        .AddCards(Exosisters.ExosisterReturnia, 2)
        .AddCards(Exosisters.ExosisterVadis, 2)

        // Staple Spells
        .AddCards(Generic.TripleTacticsTalent, 2)
        .AddCards(Generic.CalledByTheGrave, 2)
        .AddCards(Generic.CrossoutDesignator, 1)

        // Staple Traps
        .AddCards(Generic.SolemnJudgement, 2)
        .AddCards(Generic.InfiniteImpermanence, 2)

        // Staple Monsters
        .AddCards(Generic.MaxxC, 2)
        .AddCards(Generic.AshBlossomAndJoyousSpring, 2)
        .AddCards(Generic.NibiruThePrimalBeing, 1)
        .AddCards(Generic.DimensionShifter, 1)
        .AddCards(Generic.GhostOgreAndSnowRabbit, 1)
        
        // XYZ Monsters
        .AddCards(Exosisters.ExosistersMagnifica, 2)
        .AddCards(Exosisters.ExosisterMikailis, 3)
        .AddCards(Exosisters.ExosisterKaspitell, 2)
        .AddCards(Exosisters.ExosisterAsophiel, 1)
        .AddCards(Exosisters.ExosisterGibrine, 1)
        .AddCards(Generic.DivineArsenalAA_ZEUS_SkyThunder, 1);
}