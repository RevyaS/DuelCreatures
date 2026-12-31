using ArC.CardGames.Vanguard;
using static ArC.CardGames.Vanguard.Cards.VanguardCardsFactory;

public static partial class VanguardDeckFactory
{
    public static VanguardDeckBuilder NovaGrappler_TD03 => VanguardDeckBuilder.Create()
        .SetStartingVanguard(NovaGrappler.BattleRaizer)
        .AddCards(NovaGrappler.BattleRaizer, 3)
        .AddCards(NovaGrappler.RingGirlClara, 4)
        .AddCards(NovaGrappler.CannonBall, 4)
        .AddCards(NovaGrappler.ShiningLady, 4)
        // G1
        .AddCards(NovaGrappler.BatteringMinotaur, 2)
        .AddCards(NovaGrappler.QueenOfHeart, 3)
        .AddCards(NovaGrappler.ScreaminAndDancinAnnouncerShout, 4)
        .AddCards(NovaGrappler.OasisGirl, 4)
        .AddCards(NovaGrappler.ToughBoy, 4)

        // G2
        .AddCards(NovaGrappler.NGMPrototype, 4)
        .AddCards(NovaGrappler.SuperElectromagneticLifeformStorm, 2)
        .AddCards(NovaGrappler.KingOfSword, 4)

        // G3
        .AddCards(NovaGrappler.MrInvincible, 4)
        .AddCards(NovaGrappler.DeathMetalDroid, 2)
        .AddCards(NovaGrappler.GoldRutile, 1);

    public static VanguardDeckBuilder NovaGrappler_BT01_ => VanguardDeckBuilder.Create()
        .SetStartingVanguard(NovaGrappler.BattleRaizer)
        .AddCards(NovaGrappler.BattleRaizer, 3)
        .AddCards(NovaGrappler.RingGirlClara, 4)
        .AddCards(NovaGrappler.CannonBall, 4)
        .AddCards(NovaGrappler.ShiningLady, 4)
        // G1
        .AddCards(NovaGrappler.BatteringMinotaur, 1)
        .AddCards(NovaGrappler.ScreaminAndDancinAnnouncerShout, 4)
        .AddCards(NovaGrappler.ClayDollMechanic, 4)
        .AddCards(NovaGrappler.ToughBoy, 4)

        // G2
        .AddCards(NovaGrappler.BrutalJack, 3)
        .AddCards(NovaGrappler.SuperElectromagneticLifeformStorm, 2)
        .AddCards(NovaGrappler.HungryDumpty, 4)
        .AddCards(NovaGrappler.KingOfSword, 4)

        // G3
        .AddCards(NovaGrappler.MrInvincible, 4)
        .AddCards(NovaGrappler.AsuraKaiser, 4);
}