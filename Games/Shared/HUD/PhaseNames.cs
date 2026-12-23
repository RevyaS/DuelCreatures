using System;
using System.Text.RegularExpressions;
using ArC.CardGames;
using ArC.CardGames.Rules;

/// <summary>
/// How a phase reads: its type's name in words, without its game's ("YuGiOhMainPhase1" is "Main Phase 1"). The game's
/// name is its session's ("YuGiOhGameSession"), so a new game has nothing to add.
/// </summary>
public static class PhaseNames
{
    const string SessionSuffix = nameof(GameSession);

    public static string Of(IPhase phase, GameSession session) => Of(phase.GetType(), session.GetType());

    public static string Of(Type phase, Type session)
    {
        var game = session.Name.EndsWith(SessionSuffix) ? session.Name[..^SessionSuffix.Length]
            : throw new ArgumentException($"{session.Name} doesn't say its game: a session's name is the game's, then {SessionSuffix}");
        var name = phase.Name.StartsWith(game) ? phase.Name[game.Length..] : phase.Name;
        return Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Za-z])(?=[0-9])", " ");
    }
}
