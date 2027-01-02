using System;
using System.Linq;
using ArC.CardGames.YuGiOh;
using GdUnit4;
using Godot;

namespace ComponentTests.YuGiOh;

/// <summary>A card's pictures: every one ArC's cards can have has its file, and the card shows them.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class YuGiOhIconsTests : ComponentTestBase
{
    [TestCase]
    public void EveryAttributeHasItsPicture()
    {
        foreach(var attribute in Enum.GetValues<YuGiOhAttribute>())
        {
            Check(ResourceLoader.Exists($"res://Assets/YuGiOh/Attributes/{attribute}-JP.svg"), $"{attribute} has no picture");
        }
        Check(ResourceLoader.Exists(YuGiOhIcons.Level) && ResourceLoader.Exists(YuGiOhIcons.Rank), "a star has no picture");
    }

    [TestCase]
    public void CardsShowTheirPictures()
    {
        var cards = YuGiOhDeckFactory.ExosisterTacticalTryDeck.MainDeck.GetCards().Concat(YuGiOhDeckFactory.ExosisterTacticalTryDeck.ExtraDeck.GetCards()).ToList();
        foreach(var card in cards)
        {
            var node = CardScenes.Create(card);
            Stage.AddChild(node);
            node.IsFront = true;
            bool Shows(string name) => node.GetNode<CardFaceIcon>($"%{name}").IsShown;
            var normal = card is YuGiOhSpellCard { Property: SpellProperty.NORMAL } or YuGiOhTrapCard { Property: TrapProperty.NORMAL };
            Same(card is not YuGiOhMonsterCard && !normal, Shows("Property"), $"{card.Name} shows a property");
            Same(card is IHasLevel or YuGiOhXYZMonsterCard, Shows("Star"), $"{card.Name} shows a star");
            Check(Shows("Attribute"), $"{card.Name} shows no Attribute");
        }
    }

    // One of each kind, whether or not a trial deck has it: a kind without a color can't be shown at all
    [TestCase]
    public void EveryKindOfCardCanBeShown()
    {
        var game = new YuGiOhDecks();
        var kinds = game.PoolOf(new DeckInfo { Name = "Any" }).Select(game.CardOf).GroupBy(card => card.GetType()).Select(kind => kind.First()).ToList();
        Check(kinds.Any(card => card is YuGiOhSynchroMonsterCard), "no Synchro Monster among them");
        foreach(var card in kinds)
        {
            var node = CardScenes.Create(card);
            Stage.AddChild(node);
            node.IsFront = true;
            Same(card is IHasLevel or YuGiOhXYZMonsterCard, node.GetNode<CardFaceIcon>("%Star").IsShown, $"{card.Name} shows a star");
        }
    }
}
