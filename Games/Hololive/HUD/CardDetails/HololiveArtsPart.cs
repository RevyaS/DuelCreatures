using System.Linq;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// A member's arts, one row each: the art's name on the left, its damage on the right. The other skills stay with the
/// SkillTextPart (set its IncludeAttacks off). Hidden for cards without arts and while one skill is in focus.
/// </summary>
[Tool]
public partial class HololiveArtsPart : VBoxContainer, ICardDetailPart
{
    [Export] public int FontSize { get; set; } = 32;
    [Export] public Color DamageColor { get; set; } = Colors.White;

    public void Show(CardDetail detail)
    {
        this.FreeChildren();
        var arts = detail.IsFocused ? [] : (detail.Card as HololiveMemberCard)?.Arts ?? [];
        foreach(var art in arts) AddChild(Row(art));
        Visible = arts.Length > 0;
    }

    private HBoxContainer Row(HololiveArt art)
    {
        var row = new HBoxContainer();
        var name = new Label
        {
            Text = art.Name,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        name.AddThemeFontSizeOverride("font_size", FontSize);
        var damage = new Label { Text = art.Damage.ToString(), HorizontalAlignment = HorizontalAlignment.Right };
        damage.AddThemeFontSizeOverride("font_size", FontSize);
        damage.AddThemeColorOverride("font_color", DamageColor);
        row.AddChild(name);
        row.AddChild(damage);
        return row;
    }
}
