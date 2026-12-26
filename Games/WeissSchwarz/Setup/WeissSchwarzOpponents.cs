using System;
using ArC.CardGames.Setup;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.WeissSchwarz.Bots;
using ArC.Common.Utils;

/// <summary>The Weiss Schwarz opponents the main screen offers; each is a bot playing its own deck.</summary>
public enum WeissSchwarzOpponentType
{
    NikkeTrialDeckBot,
    BrownDust2TrialDeckBot,
}

/// <summary>Which deck player 2 plays and how, for each <see cref="WeissSchwarzOpponentType"/>, given the game's services.</summary>
public static class WeissSchwarzOpponents
{
    static readonly WeissSchwarzOpponentType[] all = Enum.GetValues<WeissSchwarzOpponentType>();

    public static WeissSchwarzOpponentType Random() => RNGUtils.SelectRandom(all);

    /// <summary>The deck <paramref name="opponent"/> plays: a fresh one each call.</summary>
    public static WeissSchwarzDeckBuilder DeckOf(WeissSchwarzOpponentType opponent) => opponent switch
    {
        WeissSchwarzOpponentType.NikkeTrialDeckBot => NikkeTrialDeckBot.NikkeTrialDeck,
        WeissSchwarzOpponentType.BrownDust2TrialDeckBot => BrownDust2TrialDeckBot.BrownDust2TrialDeck,
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };

    public static IPlayerInput Create(WeissSchwarzOpponentType opponent, BotDifficulty difficulty, WeissSchwarzServices services) => opponent switch
    {
        WeissSchwarzOpponentType.NikkeTrialDeckBot => new NikkeTrialDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        WeissSchwarzOpponentType.BrownDust2TrialDeckBot => new BrownDust2TrialDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };
}
