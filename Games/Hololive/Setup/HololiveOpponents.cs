using System;
using ArC.CardGames.Hololive;
using ArC.CardGames.Hololive.Bots;
using ArC.CardGames.Setup;
using ArC.Common.Utils;

/// <summary>The Hololive opponents the main screen offers; each is a bot playing its own deck.</summary>
public enum HololiveOpponentType
{
    HajimeStarterDeckBot,
    TokinoSoraDeckBot,
    AZKiDeckBot,
}

/// <summary>
/// Which deck player 2 plays and how, for each <see cref="HololiveOpponentType"/>, given the game's services
/// (HololiveSessionBuilder.Player2).
/// </summary>
public static class HololiveOpponents
{
    static readonly HololiveOpponentType[] all = Enum.GetValues<HololiveOpponentType>();

    public static HololiveOpponentType Random() => RNGUtils.SelectRandom(all);

    /// <summary>The profile <paramref name="opponent"/> plays with: a fresh deck each call.</summary>
    public static HololivePlayerProfile ProfileOf(HololiveOpponentType opponent) => opponent switch
    {
        HololiveOpponentType.HajimeStarterDeckBot => new(HajimeStarterDeckBot.Deck),
        HololiveOpponentType.TokinoSoraDeckBot => new(TokinoSoraDeckBot.Deck),
        HololiveOpponentType.AZKiDeckBot => new(AZKiDeckBot.Deck),
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };

    public static IPlayerInput Create(HololiveOpponentType opponent, BotDifficulty difficulty, HololiveServices services) => opponent switch
    {
        HololiveOpponentType.HajimeStarterDeckBot => new HajimeStarterDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        HololiveOpponentType.TokinoSoraDeckBot => new TokinoSoraDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        HololiveOpponentType.AZKiDeckBot => new AZKiDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };
}
