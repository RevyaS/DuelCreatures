using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;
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

    public static YuGiOhDeckBuilder CyberDragonTacticalTryDeck => YuGiOhDeckBuilder.Create()
        // Monsters
        .AddCards(CyberDragons.CyberDragonHerz, 2)
        .AddCards(CyberDragons.CyberDragonNachster, 1)
        .AddCards(CyberDragons.CyberDragonCore, 3)
        .AddCards(CyberDragons.CyberDragon, 3)
        .AddCards(Cyberdarks.CyberDarkChimera, 1)

        // Other monsters
        .AddCards(Galaxies.GalaxySoldier, 2)
        .AddCards(Therions.TherionKingRegulus, 1)
        .AddCards(Kaijus.JizukiruTheStarDestroyingKaiju, 1)

        // Spells
        .AddCards(Cybers.CyberDarkWorld, 1)
        .AddCards(Cybers.CyberEmergency, 3)
        .AddCards(Cybers.CyberRepairPlant, 1)

        // Other spells
        .AddCards(Generic.MachineDuplication, 1)
        .AddCards(Generic.PowerBond, 2)
        .AddCards(Generic.ClockworkNight, 2)

        // Staple Monsters
        .AddCards(Generic.MaxxC, 2)
        .AddCards(Generic.AshBlossomAndJoyousSpring, 2)

        // Staple Spells
        .AddCards(Raigekis.Raigeki, 1)
        .AddCards(Raigekis.LightningStorm, 2)
        .AddCards(Harpies.HarpiesFeatherDuster, 1)
        .AddCards(Generic.TripleTacticsTalent, 1)
        .AddCards(Generic.TripleTacticsThrust, 1)
        .AddCards(Generic.SalesBan, 1)
        .AddCards(Generic.CalledByTheGrave, 2)
        .AddCards(Forbidden.ForbiddenDroplet, 1)

        // Staple traps
        .AddCards(Generic.InfiniteImpermanence, 1)
        .AddCards(Generic.RedReboot, 1)

        // Fusions
        .AddCards(Chimeratechs.ChimeratechRampageDragon, 1)
        .AddCards(Chimeratechs.ChimeratechFortressDragon, 1)
        .AddCards(Chimeratechs.ChimeratechMegafleetDragon, 1)
        .AddCards(Cybers.CyberTwinDragon, 1)
        .AddCards(Cybers.CyberEndDragon, 1)

        // Links
        .AddCards(Cybers.CyberDragonSieger, 1)
        .AddCards(Salamangreats.SalamangreatAlmiraj, 1)
        .AddCards(SkyStrikers.SkyStrikerAceAzalea, 1)

        // Xyz
        .AddCards(Cybers.CyberDragonNova, 1)
        .AddCards(Cybers.CyberDragonInfinity, 1);

    public static YuGiOhDeckBuilder PulseOfTheKingStructureDeck => PulseOfTheKingStructureDeckBot.PulseOfTheKingDeck;
}