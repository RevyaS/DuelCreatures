using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using GdUnit4;
using Godot;

namespace ComponentTests.Hololive;

/// <summary>An art's damage on a member's details and bubble: with the effects on it, while the member is on the stage.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed partial class HololiveArtsDamageTests : ComponentTestBase
{
    // Every art deals this much more than printed
    sealed partial class Damages(int more) : Control, IProvide<IArtDamages>, IArtDamages
    {
        IArtDamages IProvide<IArtDamages>.Value() => this;
        public int DamageOf(CardInPlay member, HololiveArt art) => art.Damage + more;
    }

    [TestCase(20, Timeout = 60000)]
    [TestCase(0, Timeout = 60000)]
    public async Task AnArtsDamageCountsEffects_OnTheStageOnly(int more)
    {
        var (member, zone) = await HololiveMembers.WithAttachments();
        var art = ((HololiveMemberCard)member.Card).Arts[0];
        var damages = new Damages(more);
        Stage.AddChild(damages);
        var bubble = GD.Load<PackedScene>("res://Games/Hololive/HUD/HololiveArtsBubble.tscn").Instantiate<CardBubble>();
        var part = bubble.Descendants<HololiveArtsPart>().Single();
        part.Owner = null;
        part.GetParent().RemoveChild(part);
        bubble.Free();
        damages.AddChild(part);

        part.Show(new CardDetail(member.Card, zone, []));
        ShowsDamage($"{art.Damage + more}", more > 0 ? part.RaisedColor : part.DamageColor);
        part.Show(new CardDetail(member.Card));
        ShowsDamage($"{art.Damage}", part.DamageColor);

        void ShowsDamage(string text, Color color)
        {
            var label = part.GetChildren().First().Descendants<Label>().First(label => label.HorizontalAlignment == HorizontalAlignment.Right);
            Same(text, label.Text, "the damage");
            Same(color, label.GetThemeColor("font_color"), "its colour");
        }
    }
}
