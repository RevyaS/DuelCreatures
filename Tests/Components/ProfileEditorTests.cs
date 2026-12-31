using System.Threading.Tasks;
using GdUnit4;
using Godot;

/// <summary>The dev scene that changes a saved profile.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class ProfileEditorTests : ComponentTestBase
{
    [TestCase]
    public async Task SelectAllPicksEveryTestDeck()
    {
        var editor = await Put<ProfileEditor>("res://DataGenerators/ProfileEditor.tscn", 1000, _ => { });
        var list = editor.GetNode<ItemList>("%TestDeckList");
        Check(list.ItemCount > 0, "there are no test decks");
        // One picked by hand stays picked
        list.Select(0, single: false);
        editor.GetNode<Button>("%SelectAllDecksButton").EmitSignal(BaseButton.SignalName.Pressed);
        Same(list.ItemCount, list.GetSelectedItems().Length, "test decks picked");
    }
}
