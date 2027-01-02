using System;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Hololive;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Vanguard;
using ArC.CardGames.WeissSchwarz;
using ArC.CardGames.YuGiOh;
using GdUnit4;
using static ComponentTestBase;

namespace ComponentTests.Hud;

/// <summary>A phase reads without its game's name.</summary>
[TestSuite]
public sealed class PhaseNamesTests
{
    [TestCase]
    public void ReadsInWords()
    {
        Same("Main Phase 1", PhaseNames.Of(typeof(YuGiOhMainPhase1), typeof(YuGiOhGameSession)), "YuGiOh's first main phase");
        Same("Main Phase", PhaseNames.Of(typeof(WeissSchwarzMainPhase), typeof(WeissSchwarzGameSession)), "Weiss Schwarz's main phase");
        Same("Ride Phase", PhaseNames.Of(typeof(RidePhase), typeof(VanguardGameSession)), "a phase not named after its game");
    }

    [TestCase]
    public void NoGameIsNamed()
    {
        foreach(var session in new[] { typeof(YuGiOhGameSession), typeof(VanguardGameSession), typeof(HololiveGameSession), typeof(WeissSchwarzGameSession), typeof(OnePieceGameSession) })
        {
            var phases = session.Assembly.GetTypes().Where(type => typeof(IPhase).IsAssignableFrom(type) && !type.IsAbstract).ToList();
            Check(phases.Count > 0, $"no phases found beside {session.Name}");
            foreach(var phase in phases)
            {
                var name = PhaseNames.Of(phase, session);
                Check(!new[] { "Yu Gi", "Vanguard", "Hololive", "Weiss", "One Piece" }.Any(name.Contains), $"{phase.Name} reads as \"{name}\"");
            }
        }
    }
}
