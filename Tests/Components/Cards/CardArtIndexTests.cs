using ArC.CardGames.Vanguard.Cards;
using DuelCreatures.Data;
using GdUnit4;
using Godot;
using static ComponentTestBase;

namespace ComponentTests.Cards;

/// <summary>Card art is found by its file name, whatever folder it's in.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class CardArtIndexTests
{
    [TestCase]
    public void FindsArtInAnyFolder()
    {
        var index = new CardArtIndex([ "res://Art/Loose.png", "res://Art/Kagero/TD02/DragonKnightAleph.png", "res://Art/Kagero/notes.txt" ]);
        Same("res://Art/Loose.png", index.Find("Loose"), "art right in the art folder");
        Same("res://Art/Kagero/TD02/DragonKnightAleph.png", index.Find("DragonKnightAleph"), "art two folders deep");
        Same(null, index.Find("notes"), "a file that isn't an image");
        Same(null, index.Find("Missing"), "art that isn't there");
    }

    [TestCase]
    public void PrefersArtWithTheCardsNumber()
    {
        var index = new CardArtIndex([ "res://Art/AsuraKaiser.png", "res://Art/V/AsuraKaiserVBT01012.png" ]);
        Same("res://Art/V/AsuraKaiserVBT01012.png", index.Find("AsuraKaiser", "AsuraKaiserVBT01012"), "the V card's own art");
        Same("res://Art/AsuraKaiser.png", index.Find("AsuraKaiser", "AsuraKaiserBT01008"), "the original, whose art has no number");
        Same(null, index.Find("Barri", "BarriBT01015"), "art that isn't there");
    }

    [TestCase]
    public void OnlyVCardsNamedLikeAnOriginalNeedANumber()
    {
        Same(true, CardRegistry.ArC.IsRemake(VanguardCardsFactory.NovaGrappler.V_AsuraKaiser), "the V card");
        Same(false, CardRegistry.ArC.IsRemake(VanguardCardsFactory.NovaGrappler.AsuraKaiser), "the original");
    }

    [TestCase]
    public void NamesDuplicates()
    {
        var index = new CardArtIndex([ "res://Art/TD02/Aleph.png", "res://Art/BT01/Aleph.png", "res://Art/BT01/Barri.png" ]);
        Same("res://Art/BT01/Aleph.png", index.Find("Aleph"), "the one used of two");
        Same(1, index.Duplicates.Count, "names used twice");
        Same(2, index.Duplicates["Aleph"].Count, "places it was found");
    }

    [TestCase]
    public void ReadsFoldersInFolders()
    {
        const string Root = "user://card_art_test";
        DirAccess.MakeDirRecursiveAbsolute($"{Root}/Nikke/Yellow");
        var image = Image.CreateEmpty(2, 2, false, Image.Format.Rgb8);
        try
        {
            image.SavePng($"{Root}/Nikke/Yellow/Privaty.png");
            // Godot lists an image of the project by the .import file it makes next to it
            using(FileAccess.Open($"{Root}/Nikke/Yellow/Privaty.png.import", FileAccess.ModeFlags.Write)) { }
            Same($"{Root}/Nikke/Yellow/Privaty.png", CardArtIndex.Of(Root).Find("Privaty"), "an image two folders down");
        }
        finally
        {
            foreach(var path in new[] { "/Nikke/Yellow/Privaty.png.import", "/Nikke/Yellow/Privaty.png", "/Nikke/Yellow", "/Nikke", "" }) DirAccess.RemoveAbsolute(Root + path);
        }
    }
}
