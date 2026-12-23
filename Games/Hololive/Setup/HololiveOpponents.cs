using System;
using System.Collections.Generic;
using ArC.CardGames.Bots;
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

    /// <summary>Any one of the opponents (the Random choice).</summary>
    public static HololiveOpponentType Random() => RNGUtils.SelectRandom(all);

    /// <summary>The profile <paramref name="opponent"/> plays with: a fresh deck each call.</summary>
    public static HololivePlayerProfile ProfileOf(HololiveOpponentType opponent) => opponent switch
    {
        HololiveOpponentType.HajimeStarterDeckBot => HajimeStarterDeckBot.Profile(),
        HololiveOpponentType.TokinoSoraDeckBot => new(TokinoSoraDeckBot.TokinoSoraDeck),
        HololiveOpponentType.AZKiDeckBot => AZKiDeckBot.Profile(),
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

/// <summary>A deck the player can pick for a Hololive game: its name, and a fresh copy each game.</summary>
public sealed record HololiveDeckChoice(string Label, Func<HololiveDeckBuilder> Build) : IDeckChoice
{
    /// <summary>The decks the main screen lists.</summary>
    public static IReadOnlyList<HololiveDeckChoice> All { get; } =
    [
        new("Todoroki Hajime (hSD05)", () => HololiveDeckFactory.TodorokiHajime_SD05),
        new("Tokino Sora (hSD01)", () => HololiveDeckFactory.TokinoSora_SD01),
        new("AZKi (hSD01)", () => HololiveDeckFactory.AZKi_SD01),
    ];
}
