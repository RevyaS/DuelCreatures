using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Hud;

/// <summary>The dialog only shows the result it's given.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class GameOverDialogTests : ComponentTestBase
{
    [TestCase]
    public async Task ShowsTheTickets()
    {
        var dialog = await Put<GameOverDialog>("res://Games/Shared/HUD/GameOverDialog.tscn", 700, _ => {});
        dialog.Set(playerWins: true, ticketsGained: 250);
        Same(dialog.WinText, dialog.GetNode<Label>("%Result").Text, "the result");
        Same("Tickets: 250", dialog.GetNode<Label>("%TicketGained").Text, "the tickets");
        dialog.Set(playerWins: false, ticketsGained: null);
        Check(!dialog.GetNode<Label>("%TicketGained").Visible, "tickets show without a profile");
    }
}
