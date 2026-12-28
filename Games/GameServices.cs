// What each game's session builder gives the players' inputs (the game, its events, data query and logger): ArC's
// GameServices with that game's types, under a short name
global using HololiveServices = ArC.CardGames.Premade.GameServices<ArC.CardGames.Hololive.HololiveGame, ArC.CardGames.Hololive.HololiveGameDataQuery, ArC.CardGames.ILogger>;
global using OnePieceServices = ArC.CardGames.Premade.GameServices<ArC.CardGames.OnePiece.OnePieceGame, ArC.CardGames.OnePiece.OnePieceGameDataQuery, ArC.CardGames.ILogger>;
global using VanguardServices = ArC.CardGames.Premade.GameServices<ArC.CardGames.Vanguard.VanguardGame, global::VanguardGameDataQuery, ArC.CardGames.Vanguard.Flow.IVanguardLogger>;
global using WeissSchwarzServices = ArC.CardGames.Premade.GameServices<ArC.CardGames.WeissSchwarz.WeissSchwarzGame, ArC.CardGames.WeissSchwarz.WeissSchwarzGameDataQuery, ArC.CardGames.ILogger>;
global using YuGiOhServices = ArC.CardGames.Premade.GameServices<ArC.CardGames.YuGiOh.YuGiOhGame, ArC.CardGames.YuGiOh.YuGiOhGameDataQuery, ArC.CardGames.ILogger>;
