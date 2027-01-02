using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ArC.CardGames.Hololive;
using GdUnit4;
using Godot;

namespace ComponentTests.Hololive;

/// <summary>The bubble of a member's arts: it stays on the screen beside the card, as tall as what's in it.</summary>
[TestSuite]
[TestCategory("Shared")]
[RequireGodotRuntime]
public sealed partial class HololiveArtsBubbleTests : CardBubbleTestBase
{
    private Task<(CardBubble Bubble, Control Panel)> OpenArts(Rect2 at) => Open("res://Games/Hololive/HUD/HololiveArtsBubble.tscn", new Gate(), WithTexts().First(), at);

    // Every member with an art that says something, the longest first
    private static List<HololiveMemberCard> WithTexts() => typeof(HololiveMemberCard).Assembly.GetTypes()
        .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static)).Where(field => field.FieldType == typeof(HololiveMemberCard))
        .Select(field => (HololiveMemberCard)field.GetValue(null)!)
        .Where(card => LongestText(card) > 0).OrderByDescending(LongestText).ToList();

    private static int LongestText(HololiveMemberCard card) => card.Arts.Select(art => art.Text?.ToString().Length ?? 0).DefaultIfEmpty().Max();

    [TestCase(Timeout = 60000)]
    public async Task ItIsAsTallAsItsTexts_AboveTheCard()
    {
        var card = new Rect2(460, 1300, 160, 220);
        var (bubble, panel) = await OpenArts(card);
        foreach(var member in WithTexts())
        {
            bubble.Show(new CardDetail(member), (Control)bubble.GetParent().GetChild(1));
            for(int i = 0; i < 3; i++) await LaidOut();
            var labels = panel.Descendants<Label>().ToList();
            var texts = labels.Max(label => label.GetGlobalRect().Position.Y + label.GetLineCount() * label.GetLineHeight()) - labels.Min(label => label.GetGlobalRect().Position.Y);
            Near(texts, panel.Size.Y, $"the panel's height for {member.Name}", within: 90);
            Check(panel.GetGlobalRect().End.Y < card.Position.Y, $"{panel.GetGlobalRect()} covers the card {card}");
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task ItStaysOnTheScreen()
    {
        foreach(var card in new[] { new Rect2(0, 40, 160, 220), new Rect2(920, 1900, 160, 220) })
        {
            var (bubble, panel) = await OpenArts(card);
            Check(Screen.Encloses(panel.GetGlobalRect()), $"for {card}, {panel.GetGlobalRect()} is partly off the screen");
            Check(!panel.GetGlobalRect().Intersects(card), $"{panel.GetGlobalRect()} covers the card {card}");
            bubble.GetParent().Free();
        }
    }
}
