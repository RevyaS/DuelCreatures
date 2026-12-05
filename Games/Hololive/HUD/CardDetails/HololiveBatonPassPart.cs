using System.Linq;
using ArC.CardGames.Hololive;
using Godot;

/// <summary>
/// A member's baton pass cost, at the right end of its row: its <see cref="Text"/> then one cheer icon per cheer,
/// drawn like the arts' costs (the HololiveArtsPart in the same details: its icons and sizes). Hidden for other cards.
/// </summary>
[Tool]
public partial class HololiveBatonPassPart : HBoxContainer, ICardDetailPart
{
    [Export] public string Text { get; set; } = "Baton Pass";
    [Export] public int FontSize { get; set; } = 26;
    [Export] public int Gap { get; set; } = 10;

    public void Show(CardDetail detail)
    {
        this.FreeChildren();
        if(detail.Card is not HololiveMemberCard member)
        {
            Visible = false;
            return;
        }
        Alignment = AlignmentMode.End;
        AddThemeConstantOverride("separation", Gap);
        var label = new Label { Text = Text, MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        AddChild(label);
        var arts = Owner?.Descendants<HololiveArtsPart>().FirstOrDefault()
            ?? throw new System.InvalidOperationException($"{GetPath()} draws its cost with a HololiveArtsPart in the same details; add one");
        AddChild(arts.Cost(member.BatonPassCost));
        Visible = true;
    }
}
