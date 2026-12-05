using System.Linq;
using ArC.CardGames.Hololive;
using ArC.Common.Attributes;
using Godot;

/// <summary>
/// A member's last footer row: its tags at the left (each as <see cref="TagFormat"/>, e.g. "#ReGLOSS"), and its baton
/// pass cost at the right end: its <see cref="Text"/> then one cheer icon per cheer, drawn like the arts' costs (the
/// HololiveArtsPart in the same details: its icons and sizes). Hidden for other cards.
/// </summary>
[Tool]
public partial class HololiveBatonPassPart : HBoxContainer, ICardDetailPart
{
    [Export] public string Text { get; set; } = "Baton Pass";
    [Export] public int FontSize { get; set; } = 26;
    [Export] public int Gap { get; set; } = 10;
    /// <summary>How one tag reads: {0} is its name.</summary>
    [Export] public string TagFormat { get; set; } = "#{0}";
    /// <summary>Between two tags.</summary>
    [Export] public string TagSeparator { get; set; } = " ";
    [Export] public int TagFontSize { get; set; } = 22;

    public void Show(CardDetail detail)
    {
        this.FreeChildren();
        if(detail.Card is not HololiveMemberCard member)
        {
            Visible = false;
            return;
        }
        AddThemeConstantOverride("separation", Gap);
        // The tags take the room left of the cost, wrapping when they don't fit
        var tags = new Label
        {
            Text = string.Join(TagSeparator, member.Tags.Select(tag => string.Format(TagFormat, tag.GetEnumName()))),
            MouseFilter = MouseFilterEnum.Ignore,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        tags.AddThemeFontSizeOverride("font_size", TagFontSize);
        AddChild(tags);
        var label = new Label { Text = Text, MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        AddChild(label);
        var arts = Owner?.Descendants<HololiveArtsPart>().FirstOrDefault()
            ?? throw new System.InvalidOperationException($"{GetPath()} draws its cost with a HololiveArtsPart in the same details; add one");
        AddChild(arts.Cost(member.BatonPassCost));
        Visible = true;
    }
}
