using System.Linq;
using GdUnit4;
using Godot;

namespace ComponentTests.Hud;

/// <summary>The tags games share show as icons (SkillTags.tres), and the rest stays as written.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class SkillTagsTests : ComponentTestBase
{
    [TestCase]
    public void EachTagHasItsOwnIcon()
    {
        Reads("[ACT][1/turn][1 Material] Negate", "<act><once_per_turn>[1 Material] Negate");
        Reads("[Auto][Hand][1/Turn by name] If", "<auto>[Hand]<once_per_turn_by_name> If");
        Reads("[1/Turn by card name] If", "<once_per_turn_by_name> If");
        Reads("[AUTO][1 Effect/turn by name][GY] If", "<auto><one_effect_per_turn_by_name>[GY] If");
        Reads("[CONT] Can attack twice", "<cont> Can attack twice");
        Reads("[QUICK][1/turn] When", "<quick><once_per_turn> When");
        Reads("[ACT][Quick] Quick play", "<act><quick> Quick play");
        Reads("[1/Chain] When", "<once_per_chain> When");
        Reads("[1 Material] Act twice per turn", "[1 Material] Act twice per turn");
    }

    private static void Reads(string text, string expected)
    {
        var tags = GD.Load<SkillTags>("res://Games/Shared/HUD/CardDetails/SkillTags.tres");
        Same(expected, string.Concat(tags.Split(text).Select(piece => piece switch
        {
            TextPiece.Icon { Texture: TextBanner banner } => $"<{banner.Background!.ResourcePath.GetFile().GetBaseName()}>",
            TextPiece.Words words => words.Text,
            _ => "?",
        })), text);
    }
}
