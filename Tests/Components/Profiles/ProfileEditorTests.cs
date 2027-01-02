using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Profiles;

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

    [TestCase]
    public void ARenamedTestDeckIsNotAddedAgain()
    {
        var profile = new Profile { Name = "Decks" };
        var decks = new YuGiOhDecks().DecksIn(profile);
        Check(DeckOf(3).AddTo(profile, "Test: Mine") is null, "the first one wasn't added");
        decks[0].Name = "Renamed";
        Same("Renamed", DeckOf(3).AddTo(profile, "Test: Mine")?.Name, "the deck that was already there");
        Same(1, decks.Count, "decks after adding it again");
        Same("Renamed", decks[0].Name, "the name it keeps");
    }

    [TestCase]
    public void ATestDeckWithOtherCardsReplacesTheOneOfItsName()
    {
        var profile = new Profile { Name = "Decks" };
        var decks = new YuGiOhDecks().DecksIn(profile);
        DeckOf(3).AddTo(profile, "Test: Mine");
        Check(DeckOf(2).AddTo(profile, "Test: Mine") is null, "the changed deck was skipped");
        Same(1, decks.Count, "decks of that name");
        Same(2, decks[0].Cards["Generic.MaxxC"], "its copies");
        DeckOf(1).AddTo(profile, "Test: Other");
        Same(2, decks.Count, "decks after adding one of other cards and another name");
    }

    private static TestDeck DeckOf(int copies) => new(new YuGiOhDecks(), "Mine",
        name => new DeckInfo { Name = name, Cards = new() { ["Generic.MaxxC"] = copies } });
}
