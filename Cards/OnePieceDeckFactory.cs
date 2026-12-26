using ArC.CardGames.OnePiece;
using static ArC.CardGames.OnePiece.OnePieceCardFactory;

public static class OnePieceDeckFactory
{
    public static OnePieceDeckBuilder JewelryBonney_ST24 => OnePieceDeckBuilder.Create()
        // Leader
        .SetLeader(Characters.JewelryBonney.JewelryBonney_OP07_019)

        // Characters
        .AddCharacters(Characters.ScratchmenApoo.ScratchmenApoo_EB01_015, 4)
        .AddCharacters(Characters.Urouge.Urouge_OP07_021, 4)
        .AddCharacters(Characters.Caribou.Caribou_OP07_023, 4)
        .AddCharacters(Characters.Coribou.Coribou_OP07_025, 4)
        .AddCharacters(Characters.Bartolomeo.Bartolomeo_OP07_031, 4)
        .AddCharacters(Characters.Luffy.Luffy_OP07_033, 4)
        .AddCharacters(Characters.Zoro.Zoro_OP07_034, 4)
        .AddCharacters(Characters.CaponeGangBege.CaponeGangBege_ST24_001, 4)
        .AddCharacters(Characters.KidAndKiller.KidAndKiller_ST24_002, 2)
        .AddCharacters(Characters.BasilHawkins.BasilHawkins_ST24_003, 2)
        .AddCharacters(Characters.LawAndBepo.LawAndBepo_ST24_004, 2)
        .AddCharacters(Characters.XDrake.XDrake_ST24_005, 4)

        // Events
        .AddActivatable(Events.NineSwordStyleAsura_OP07_036, 4)
        .AddActivatable(Events.MorePizza_OP07_037, 4)

        // DON!!
        .AddDon(Dons.Common, 10);

    public static OnePieceDeckBuilder Yamato_ST28 => OnePieceDeckBuilder.Create()
        // Leader
        .SetLeader(Characters.Yamato.Yamato_OP06_022)

        // Characters
        .AddCharacters(Characters.Yamato.Yamato_ST13_016, 4)
        .AddCharacters(Characters.Yamato.Yamato_ST28_005, 2)
        .AddCharacters(Characters.Inuarashi.Inuarashi_OP06_100, 4)
        .AddCharacters(Characters.Kawamatsu.Kawamatsu_OP06_103, 4)
        .AddCharacters(Characters.Kikunojo.Kikunojo_OP06_104, 4)
        .AddCharacters(Characters.Denjiro.Denjiro_OP06_109, 4)
        .AddCharacters(Characters.Nekomamushi.Nekomamushi_OP06_110, 4)
        .AddCharacters(Characters.Raizo.Raizo_OP06_112, 4)
        .AddCharacters(Characters.Ace.Ace_OP09_035, 4)
        .AddCharacters(Characters.AshuraDoji.AshuraDoji_ST28_001, 4)
        .AddCharacters(Characters.Izo.Izo_ST28_002, 4)
        .AddCharacters(Characters.Kinemon.Kinemon_ST28_003, 2)
        .AddCharacters(Characters.KouzukiMomonosuke.KouzukiMomonosuke_ST28_004, 2)

        // Events
        .AddActivatable(Events.BlazeSlice_OP07_116, 4)

        // DON!!
        .AddDon(Dons.Common, 10);
}
