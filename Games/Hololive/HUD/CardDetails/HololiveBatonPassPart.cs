using System.Collections.Generic;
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
    [Export] public string Text { get; set { field = value; RenderSample(); } } = "Baton Pass";
    [Export] public int FontSize { get; set { field = value; RenderSample(); } } = 26;
    [Export] public int Gap { get; set { field = value; RenderSample(); } } = 10;
    /// <summary>How one tag reads: {0} is its name.</summary>
    [Export] public string TagFormat { get; set { field = value; RenderSample(); } } = "#{0}";
    /// <summary>Between two tags.</summary>
    [Export] public string TagSeparator { get; set { field = value; RenderSample(); } } = " ";
    [Export] public int TagFontSize { get; set { field = value; RenderSample(); } } = 22;

    /// <summary>Editor only: the tags shown there.</summary>
    [ExportGroup("Editor preview")]
    [Export] public string[] SampleTags { get; set { field = value; RenderSample(); } } = [ "JP", "Gen0", "Song" ];

    public override void _Ready() => RenderSample();

    private void RenderSample()
    {
        if(!EditorSample.Shows(this)) return;
        EditorSample.Clear(this);
        Fill(SampleTags, new CheerCost { Colorless = 2 });
    }

    public void Show(CardDetail detail)
    {
        this.FreeChildren();
        if(detail.Card is not HololiveMemberCard member)
        {
            Visible = false;
            return;
        }
        Fill(member.Tags.Select(tag => tag.GetEnumName()), member.BatonPassCost);
        Visible = true;
    }

    private void Fill(IEnumerable<string> names, CheerCost cost)
    {
        AddThemeConstantOverride("separation", Gap);
        // The tags take the room left of the cost, wrapping when they don't fit
        var tags = new Label
        {
            Text = string.Join(TagSeparator, names.Select(name => string.Format(TagFormat, name))),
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
        AddChild(arts.Cost(cost));
    }
}
