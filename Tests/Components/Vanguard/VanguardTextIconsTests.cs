using System.Linq;
using GdUnit4;
using Godot;

namespace ComponentTests.Vanguard;

/// <summary>What Vanguard's skill texts write in letters shows as the game's icons (VanguardTextIcons.tres), and the rest stays as written.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class VanguardTextIconsTests : ComponentTestBase
{
    [TestCase]
    public void CostsAndKindsOfSkillsAreIcons()
    {
        Reads("[ACT][VC/RC][CB3] Gain +5k power", "<act>[<V>/<R>]<counter_blast>(counter 3) Gain +5k power");
        Reads("[AUTO][VC/RC][CB5 & SB8] On hit", "<auto>[<V>/<R>][<counter_blast>(counter 5) & <soul_blast>(soul 8)] On hit");
        Reads("[Auto][RC] When placed, [Counter charge 1]", "<auto>[<R>] When placed, <counter_charge>(counter 1)");
        Reads("Soul Charge 1/Counter Charge 1", "<soul_charge>(soul 1)/<counter_charge>(counter 1)");
        Reads("[CONT] Counter Charge All", "<cont> <counter_charge> All");
        Reads("[Soul blast a 'Bahr']", "[<soul_blast> a 'Bahr']");
        Reads("Soul Charge 12", "<soul_charge>(soul 12)");
        Reads("Activate this in RC, 1 critical", "Activate this in <R>, 1 critical");
        Reads("[CONT][VC] During your turn", "<cont>[<V>] During your turn");
        Reads("[AUTO][GC][CB1] Call them to (GC) at Rest", "<auto>[<G>]<counter_blast>(counter 1) Call them to (<G>) at Rest");
        Reads("[CB1 & Put a 'Bahr' from RC to Soul]", "[<counter_blast>(counter 1) & Put a 'Bahr' from <R> to Soul]");
        Reads("[ACT][Hand] Discard 1 card from your hand", "<act>[<hand>] Discard 1 card from your hand");
        Reads("[ACT][HAND] Ride", "<act>[<hand>] Ride");
        Reads("On hit Vanguard", "On hit Vanguard");
    }

    /// <summary>A longer word (a translation) makes the banner longer, by what it adds to the text.</summary>
    [TestCase]
    public void ABannerIsAsLongAsItsText()
    {
        var icons = GD.Load<VanguardTextIcons>("res://Games/Vanguard/HUD/CardDetailParts/VanguardTextIcons.tres");
        var banner = (TextBanner)((TextBanner)icons.SoulBlast).Duplicate();
        var (word, longer) = (banner.Text, "A much longer word");
        var (before, height) = (banner.GetWidth(), banner.GetHeight());
        banner.Text = longer;
        Near(banner.Writing!.WidthOf(longer, height) - banner.Writing.WidthOf(word, height), banner.GetWidth() - before, "what the longer word adds");
        banner.Text = "";
        Check(banner.GetWidth() >= (banner.LeftEnd + banner.RightEnd) * height, "a banner without text is shorter than its ends");
    }

    private static void Reads(string text, string expected)
    {
        var icons = GD.Load<VanguardTextIcons>("res://Games/Vanguard/HUD/CardDetailParts/VanguardTextIcons.tres");
        Same(expected, string.Concat(icons.Split(text).Select(piece => piece switch
        {
            TextPiece.Icon { Texture: NumberBadge badge } => $"({(badge.FillColor == icons.SoulAmount.FillColor ? "soul" : "counter")} {badge.Number})",
            TextPiece.Icon { Texture: TextBanner banner } => $"<{banner.Background!.ResourcePath.GetFile().GetBaseName()}>",
            TextPiece.Icon { Texture: var circle } when circle == icons.VanguardCircle => "<V>",
            TextPiece.Icon { Texture: var circle } when circle == icons.RearGuardCircle => "<R>",
            TextPiece.Icon { Texture: var circle } when circle == icons.GuardianCircle => "<G>",
            TextPiece.Icon { Texture: var hand } when hand == icons.Hand => "<hand>",
            TextPiece.Words words => words.Text,
            _ => "?",
        })), text);
    }
}
