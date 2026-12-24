using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using static ComponentTestBase;

/// <summary>Editing a deck within the rules of building one.</summary>
[TestSuite]
public sealed class VanguardDeckEditorTests
{
    // The clan with the most cards: enough of them for a whole deck
    static readonly string[] ids = CardRegistry.Game.Clans.Select(clan => CardRegistry.Game.GetIds(clan).ToArray()).MaxBy(cards => cards.Length)!;
    static readonly CardCatalog catalog = new(CardPoolType.ORIGINAL, new CardPool { Cards = ids.Select(id => CardData.From(id, CardRegistry.Game.Create(id))).ToList() });
    static string OfGrade(int grade, int nth = 0) => ids.Where(id => catalog.GetData(id).Grade == grade).ElementAt(nth);

    static VanguardDeckEditor Editor(int owned) => new(new DeckInfo { Name = "Test", ClanId = CardRegistry.GetClan(ids[0]).Id }, catalog, ids.ToDictionary(id => id, _ => owned));

    [TestCase]
    public void TakesTheCopiesOwnedUpToFour()
    {
        foreach(var (owned, taken) in new[] { (0, 0), (2, 2), (9, VanguardDeckRules.MaxCopies) })
        {
            var editor = Editor(owned);
            for(int i = 0; i < taken; i++) Check(editor.Add(ids[0]).Changed, $"copy {i + 1} of {owned} owned was refused");
            Check(!editor.CanAdd(ids[0]) && !editor.Add(ids[0]).Changed, $"with {owned} owned it took more than {taken}");
            Same(taken, editor.Deck.GetCount(ids[0]), $"copies with {owned} owned");
            Same(taken > 0, editor.Dirty, "changed");
        }
    }

    [TestCase]
    public void KeepsRoomForTheStarter()
    {
        var editor = Editor(4);
        foreach(var id in ids.Where(id => id != OfGrade(0))) while(editor.CanAdd(id)) editor.Add(id);
        Same(VanguardDeckRules.DeckSize - 1, editor.Deck.CardCount, "cards without a starter");
        Check(editor.SetStarter(OfGrade(0)) is { Changed: true }, "the starter had no room");
        Same(VanguardDeckRules.DeckSize, editor.Deck.CardCount, "cards with it");
    }

    [TestCase]
    public void TheStarterIsAGradeZeroTakenFromTheDeckWhenNoOtherIsFree()
    {
        var editor = Editor(1);
        var starter = OfGrade(0);
        Check(editor.SetStarter(OfGrade(1)) is { Changed: false }, "a grade 1 became the starter");
        Check(!editor.Dirty, "a refusal counts as a change");

        editor.Add(starter);
        Check(editor.SetStarter(starter) is { Changed: true }, "its only copy, in the deck, couldn't be the starter");
        Same(0, editor.Deck.Cards.Count, "copies left in the deck");
        Check(editor.SetStarter(starter) is null, "it was set twice");

        editor.MarkSaved();
        Check(editor.Remove(starter) is null && !editor.Dirty, "removing a copy took the starter");
        Check(editor.RemoveStarter() is { Changed: true } && editor.Deck.FirstVanguardId is null, "the starter stayed");
    }

    [TestCase]
    public void RenamesToAnotherNameOnly()
    {
        var editor = Editor(1);
        Check(editor.Rename("  ") is null && editor.Rename(" Test ") is null && !editor.Dirty, "no name, or the same, changed it");
        Check(editor.Rename(" New ") is { Changed: true }, "it wasn't renamed");
        Same("New", editor.Deck.Name, "the name");
    }
}
