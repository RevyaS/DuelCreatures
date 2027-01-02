using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard.Bots;
using GdUnit4;
using Godot;

namespace ComponentTests.Hud;

/// <summary>The cards an input view offers: what sticks out of them isn't cut off.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class SelectionGridTests : ComponentTestBase
{
    [TestCase]
    public async Task KeepsRoomForGrades()
    {
        var grid = await Put<SelectionGrid>("res://Games/Shared/HUD/Prompts/SelectionGrid.tscn", 1000, grid => grid.CardScale = 0.3f);
        var cards = grid.Show(RoyalPaladinTrialDeckBot.Deck.MainDeck.GetCards().Cast<CardBase>().Take(4));
        await LaidOut();
        await LaidOut();
        var shown = grid.GetGlobalRect();
        foreach(var card in cards)
        {
            var grade = card.Descendants<Control>().Single(node => node.Name == "GradePanel");
            var top = (grade.GetGlobalTransform() * Vector2.Zero).Y;
            Check(top >= shown.Position.Y, $"the grade starts at {top}, above the grid's {shown.Position.Y}");
        }
        var room = cards[0].GetGlobalRect().Position.Y - shown.Position.Y;
        Near(cards[0].Size.Y + 2 * room, grid.CustomMinimumSize.Y, "the height it asks for: its row and the room around it");
    }
}
