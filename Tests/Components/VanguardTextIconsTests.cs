using System.Linq;
using GdUnit4;
using Godot;

/// <summary>What Vanguard's skill texts write in letters shows as the game's icons (VanguardTextIcons.tres), and the rest stays as written.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardTextIconsTests : ComponentTestBase
{
    [TestCase]
    public void CostsAndKindsOfSkillsAreIcons()
    {
        Reads("[ACT][VC/RC][CB3] Gain +5k power", "<skill_act>[VC/RC]<counter_blast><counter_3> Gain +5k power");
        Reads("[AUTO][VC/RC][CB5 & SB8] On hit", "<skill_auto>[VC/RC][<counter_blast><counter_5> & <soul_blast><soul_8>] On hit");
        Reads("[Auto][RC] When placed, [Counter charge 1]", "<skill_auto>[RC] When placed, <counter_charge><counter_1>");
        Reads("Soul Charge 1/Counter Charge 1", "<soul_charge><soul_1>/<counter_charge><counter_1>");
        Reads("[CONT] Counter Charge All", "<skill_cont> <counter_charge> All");
        Reads("[Soul blast a 'Bahr']", "[<soul_blast> a 'Bahr']");
        Reads("Soul Charge 12", "<soul_charge> 12");
        Reads("Activate this in RC, 1 critical", "Activate this in RC, 1 critical");
    }

    private static void Reads(string text, string expected)
    {
        var icons = GD.Load<VanguardTextIcons>("res://Games/Vanguard/HUD/CardDetailParts/VanguardTextIcons.tres");
        Same(expected, string.Concat(icons.Split(text).Select(piece => piece switch
        {
            TextPiece.Icon icon => $"<{icon.Texture.ResourcePath.GetFile().GetBaseName()}>",
            TextPiece.Words words => words.Text,
            _ => "?",
        })), text);
    }
}
