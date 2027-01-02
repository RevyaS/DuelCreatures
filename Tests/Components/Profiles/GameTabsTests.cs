using System;
using System.Linq;
using GdUnit4;
using Godot;

namespace ComponentTests.Profiles;

/// <summary>A game's tab has a button for each of its opponents.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class GameTabsTests : ComponentTestBase
{
    [TestCase]
    public void EveryYuGiOhOpponentCanBePicked()
    {
        var tab = GD.Load<PackedScene>("res://Screens/GameTabs/YuGiOhTab.tscn").Instantiate();
        var buttons = tab.GetNode("VBoxContainer/Opponent").GetChildren().OfType<Button>().Select(button => (string)button.Name).ToList();
        tab.Free();
        foreach(var opponent in Enum.GetNames<YuGiOhOpponentType>()) Check(buttons.Contains(opponent), $"no button for {opponent}");
    }
}
