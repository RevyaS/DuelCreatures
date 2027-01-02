using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.YuGiOh;
using GdUnit4;
using Godot;

namespace ComponentTests.YuGiOh;

/// <summary>A Link Monster shows its arrows, any other card none.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class LinkArrowsTests : ComponentTestBase
{
    static CardBase LinkMonster() => new YuGiOhLinkMonsterCard("Link Test", "TEST", YuGiOhAttribute.DARK, [], 1000, [ LinkArrow.Top, LinkArrow.BottomLeft ], [ MonsterType.EFFECT ])
    {
        Materials = new LinkMaterials("2 monsters", 2),
    };

    private async Task<LinkArrows> ArrowsOf(CardBase card, bool faceUp)
    {
        var node = CardScenes.Create(card);
        Stage.AddChild(node);
        node.IsFront = faceUp;
        await LaidOut();
        return node.GetNode<LinkArrows>("%LinkArrows");
    }

    [TestCase]
    public async Task OnlyOnFaceUpLinkMonsters()
    {
        Check((await ArrowsOf(LinkMonster(), faceUp: true)).Visible, "a Link Monster shows no arrows");
        Check(!(await ArrowsOf(LinkMonster(), faceUp: false)).Visible, "a face-down Link Monster shows its arrows");
        Check(!(await ArrowsOf(NewCards(1)[0], faceUp: true)).Visible, "a normal monster shows arrows");
    }
}
