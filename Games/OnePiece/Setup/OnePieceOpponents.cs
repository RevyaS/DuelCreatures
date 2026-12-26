using System;
using ArC.CardGames.OnePiece;
using ArC.CardGames.OnePiece.Bots;
using ArC.CardGames.Setup;
using ArC.Common.Utils;

/// <summary>The One Piece opponents; each is a bot playing its own deck.</summary>
public enum OnePieceOpponentType
{
    BonneyStarterDeckBot,
    YamatoStarterDeckBot,
}

/// <summary>Which deck player 2 plays and how, for each <see cref="OnePieceOpponentType"/>, given the game's services.</summary>
public static class OnePieceOpponents
{
    static readonly OnePieceOpponentType[] all = Enum.GetValues<OnePieceOpponentType>();

    public static OnePieceOpponentType Random() => RNGUtils.SelectRandom(all);

    /// <summary>The profile <paramref name="opponent"/> plays with: a fresh deck each call.</summary>
    public static OnePiecePlayerProfile ProfileOf(OnePieceOpponentType opponent) => opponent switch
    {
        OnePieceOpponentType.BonneyStarterDeckBot => BonneyStarterDeckBot.Profile(),
        OnePieceOpponentType.YamatoStarterDeckBot => YamatoStarterDeckBot.Profile(),
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };

    public static IPlayerInput Create(OnePieceOpponentType opponent, BotDifficulty difficulty, OnePieceServices services) => opponent switch
    {
        OnePieceOpponentType.BonneyStarterDeckBot => new BonneyStarterDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        OnePieceOpponentType.YamatoStarterDeckBot => new YamatoStarterDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };
}
