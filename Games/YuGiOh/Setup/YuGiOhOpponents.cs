using System;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;
using ArC.Common.Utils;

/// <summary>The YuGiOh opponents the main screen offers; each is a bot playing its own deck.</summary>
public enum YuGiOhOpponentType
{
    ExosisterTacticalTryDeckBot,
    CyberDragonTacticalTryDeckBot,
    PulseOfTheKingStructureDeckBot,
}

/// <summary>
/// How player 2 is played and which deck it plays for each <see cref="YuGiOhOpponentType"/>, given the game's services
/// (YuGiOhSessionBuilder.Player2). The session builder creates the bot once, the first time the game asks.
/// </summary>
public static class YuGiOhOpponents
{
    static readonly YuGiOhOpponentType[] all = Enum.GetValues<YuGiOhOpponentType>();

    public static YuGiOhOpponentType Random() => RNGUtils.SelectRandom(all);

    /// <summary>The deck <paramref name="opponent"/> plays: a fresh one each call.</summary>
    public static YuGiOhDeckBuilder DeckOf(YuGiOhOpponentType opponent) => opponent switch
    {
        YuGiOhOpponentType.ExosisterTacticalTryDeckBot => YuGiOhDeckFactory.ExosisterTacticalTryDeck,
        YuGiOhOpponentType.CyberDragonTacticalTryDeckBot => YuGiOhDeckFactory.CyberDragonTacticalTryDeck,
        YuGiOhOpponentType.PulseOfTheKingStructureDeckBot => PulseOfTheKingStructureDeckBot.PulseOfTheKingDeck,
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };

    public static IPlayerInput Create(YuGiOhOpponentType opponent, BotDifficulty difficulty, YuGiOhServices services) => opponent switch
    {
        YuGiOhOpponentType.ExosisterTacticalTryDeckBot => new ExosisterTacticalTryDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        YuGiOhOpponentType.CyberDragonTacticalTryDeckBot => new CyberDragonTacticalTryDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        YuGiOhOpponentType.PulseOfTheKingStructureDeckBot => new PulseOfTheKingStructureDeckBot(services.Game.Player2, services.DataQuery, difficulty),
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };
}
