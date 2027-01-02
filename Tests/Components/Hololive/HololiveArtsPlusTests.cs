using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;

namespace ComponentTests.Hololive;

/// <summary>The "Arts +X" mark on a member whose arts are raised.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class HololiveArtsPlusTests : ComponentTestBase
{
    [TestCase(0)]
    [TestCase(90)]
    [TestCase(180)]
    public async Task ArtsPlusShowsOnTheCard_UprightWhicheverWayItIsTurned(int turned)
    {
        var (member, _) = await HololiveMembers.WithAttachments();
        var card = (HololiveCardComponent)CardScenes.Create(member.Card);
        Stage.AddChild(card);
        card.RotationDegrees = turned;
        var mark = card.Descendants<ArtsPlusMark>().Single();
        Check(!mark.Visible, "a card not in play has Arts+");

        card.ShowInPlay(new MemberState([], 100, 0, ArtsPlus: 30));
        await LaidOut();
        var value = mark.GetNode<Label>("%Value");
        Check(mark.Visible, "no mark for Arts+30");
        Same("Arts +30", value.Text, "the tag");
        Near(0, value.GetGlobalTransform().Rotation, "the tag's turn on the screen", within: 0.01f);

        card.ShowsStats = false;
        Check(mark.Visible, "it goes where the slot shows the stats");
        card.IsFront = false;
        Check(!mark.Visible, "a face-down card shows it");
        card.IsFront = true;
        card.ShowInPlay(new MemberState([], 100, 0, ArtsPlus: 0));
        Check(!mark.Visible, "it stays once the Arts+ is over");
    }
}
