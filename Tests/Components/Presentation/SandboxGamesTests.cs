using System.Linq;
using GdUnit4;
using static ComponentTestBase;

namespace ComponentTests.Presentation;

/// <summary>The animation sandbox lists everything its games' presentations have, by itself.</summary>
[TestSuite]
public sealed class SandboxGamesTests
{
    [TestCase]
    public void ListsEveryMoveOnce()
    {
        foreach(var game in SandboxGames.All)
        {
            var names = game.Samples().Where(sample => sample.Group != "Sounds").Select(sample => sample.Name).ToList();
            foreach(var move in game.Presentation.Moves.Keys.Append(CardMoves.DeckToHand).Append(CardMoves.ToHand).Append(CardMoves.ToDeck))
            {
                Same(1, names.Count(name => name == move.Name), $"{game.Name}'s {move.Name} in the list");
            }
            Same(names.Count, names.Distinct().Count(), $"{game.Name}'s different names");
        }
    }

    [TestCase]
    public void ListsKeyframesByThemselves()
    {
        var names = SandboxGames.All.Single(game => game.Presentation is YuGiOhPresentation).Samples().Select(sample => sample.Name).ToList();
        foreach(var name in new[] { nameof(YuGiOhPresentation.Rise), nameof(YuGiOhPresentation.RiseFromHand), nameof(PresentationConfig.StatChangePulse) })
        {
            Check(names.Contains(name), $"{name} isn't listed");
        }
    }

    [TestCase]
    public void EveryMoveOfAGameHasItsRoute()
    {
        foreach(var game in SandboxGames.All)
        {
            foreach(var move in game.Presentation.Moves.Keys)
            {
                Check(game.Routes.ContainsKey(move) || game.Effects.Any(effect => effect.Name == move.Name), $"{game.Name}'s {move.Name} has no route on the stage");
            }
        }
    }
}
