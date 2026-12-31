using System;
using System.Linq;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using ArC.CardGames.Vanguard.Bots;
using ArC.Common.Utils;

/// <summary>The Vanguard opponents: bots playing their own deck, which the main screen offers, and the AI.</summary>
public enum VanguardOpponentType
{
    RULE_BOT_ROYAL_PALADIN_TRIAL_DECK,
    RULE_BOT_KAGERO_TRIAL_DECK,
    RULE_BOT_OTT_TRIAL_DECK,
    RULE_BOT_NOVA_GRAPPLER_TRIAL_DECK,
    AI
}

/// <summary>
/// Which deck player 2 plays and how, for each <see cref="VanguardOpponentType"/>, given the game's services
/// (VanguardSessionBuilder.Player2). The session builder creates the player once, the first time the game asks: bots and
/// the AI keep their state for the whole game.
/// </summary>
public static class VanguardOpponents
{
    const string AIModelPath = "res://Scripts/VanguardAI/CurrentAI.onnx";

    // Not the AI: it's off (CreateAI)
    static readonly VanguardOpponentType[] bots = [ ..Enum.GetValues<VanguardOpponentType>().Where(opponent => opponent != VanguardOpponentType.AI) ];

    static readonly VanguardPlaystyle[] playstyles = [ ..VanguardPlaystyle.All ];

    /// <summary>One of the bots.</summary>
    public static VanguardOpponentType Random() => RNGUtils.SelectRandom(bots);

    /// <summary>The profile <paramref name="opponent"/> plays with.</summary>
    public static VanguardPlayerProfile ProfileOf(VanguardOpponentType opponent) => opponent switch
    {
        VanguardOpponentType.RULE_BOT_ROYAL_PALADIN_TRIAL_DECK => new(RoyalPaladinTrialDeckBot.Deck),
        VanguardOpponentType.RULE_BOT_KAGERO_TRIAL_DECK => new(KageroTrialDeckBot.Deck),
        VanguardOpponentType.RULE_BOT_OTT_TRIAL_DECK => new(OracleThinkTankTrialDeckBot.Deck),
        VanguardOpponentType.RULE_BOT_NOVA_GRAPPLER_TRIAL_DECK => new(NovaGrapplerTrialDeckBot.Deck),
        VanguardOpponentType.AI => new(VanguardDeckFactory.RoyalPaladinTrialDeck),
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };

    public static IPlayerInput Create(VanguardOpponentType opponent, BotDifficulty difficulty, VanguardServices services) => opponent switch
    {
        VanguardOpponentType.RULE_BOT_ROYAL_PALADIN_TRIAL_DECK => new RoyalPaladinTrialDeckBot(services.Game.Player2, services.DataQuery, difficulty) { Playstyle = RandomPlaystyle() },
        VanguardOpponentType.RULE_BOT_KAGERO_TRIAL_DECK => new KageroTrialDeckBot(services.Game.Player2, services.DataQuery, difficulty) { Playstyle = RandomPlaystyle() },
        VanguardOpponentType.RULE_BOT_OTT_TRIAL_DECK => new OracleThinkTankTrialDeckBot(services.Game.Player2, services.DataQuery, difficulty) { Playstyle = RandomPlaystyle() },
        VanguardOpponentType.RULE_BOT_NOVA_GRAPPLER_TRIAL_DECK => new NovaGrapplerTrialDeckBot(services.Game.Player2, services.DataQuery, difficulty) { Playstyle = RandomPlaystyle() },
        VanguardOpponentType.AI => CreateAI(services),
        _ => throw new NotSupportedException($"{opponent} is not a supported opponent"),
    };

    // Each game the bot plays its deck in another way
    static VanguardPlaystyle RandomPlaystyle() => RNGUtils.SelectRandom(playstyles);

    // ArC.VanguardAI isn't on the rewritten ArC yet (it still plans with the old skill services): the AI opponent is off until it is
    static IPlayerInput CreateAI(VanguardServices services)
        => throw new NotSupportedException($"The AI opponent ({AIModelPath}) waits for ArC.VanguardAI to move to the rewritten ArC");
}
