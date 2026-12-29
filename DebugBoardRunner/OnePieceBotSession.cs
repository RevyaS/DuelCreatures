using ArC.CardGames.OnePiece;
using ArC.CardGames.OnePiece.Bots;
using ArC.CardGames.Setup;

/// <summary>Debug only: the Bonney and Yamato starter deck bots play a whole One Piece game (see BotSessionScreen). Run it with F6.</summary>
public partial class OnePieceBotSession : BotSessionScreen<OnePieceGameSession, OnePiecePlayArea, OnePieceBoardView, OnePieceInputProvider>
{
    protected override OnePieceGameSession Build() => new OnePieceSessionBuilder()
        .Player1(BonneyStarterDeckBot.Profile(), services =>
            new BonneyStarterDeckBot(services.Game.Player1, services.DataQuery, BotDifficulty.MASTER))
        .Player2(YamatoStarterDeckBot.Profile(), services =>
            new YamatoStarterDeckBot(services.Game.Player2, services.DataQuery, BotDifficulty.MASTER))
        .WithLogger(new GodotLogger())
        .Build().Session;

    protected override BoardSleeves Sleeves => BoardSleeves.Defaults<OnePieceCard>();
}
