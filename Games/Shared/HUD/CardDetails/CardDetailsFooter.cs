using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// A panel of card detail parts (%List, in a %Scroll) at the bottom of the card, only as tall as what they show: hidden
/// when none of the parts shows anything. Its first <see cref="RowsInside"/> rows sit inside the card, so one or two
/// rows are a footer of one or two rows; more run on below the card's bottom edge. A row is one line of text or one row
/// of a list part (e.g. an art). Anchor it to its parent's bottom edge (top and bottom anchors at 1).
/// </summary>
[Tool]
public partial class CardDetailsFooter : PanelContainer
{
    int rowsInside = 2;

    /// <summary>How many rows stay inside the card; the rest go below it.</summary>
    [Export(PropertyHint.Range, "1, 10, 1, or_greater")]
    public int RowsInside
    {
        get => rowsInside;
        set { rowsInside = value; Fit(); }
    }

    ScrollContainer? scroll;
    Control? list;
    // Looked up when used: in the editor, rebuilding the C# project resets these fields while the node stays ready
    ScrollContainer Scroll => scroll ??= GetNode<ScrollContainer>("%Scroll");
    Control List => list ??= GetNode<Control>("%List");

    public override void _Ready()
    {
        List.MinimumSizeChanged += QueueFit;
        List.ChildOrderChanged += QueueFit;
        foreach(var part in List.GetChildren().OfType<CanvasItem>()) part.VisibilityChanged += QueueFit;
        foreach(var text in List.GetChildren().OfType<RichTextLabel>()) text.Finished += QueueFit;
        QueueFit();
    }

    // Text is laid out a frame later: measured then
    private void QueueFit() => Callable.From(Fit).CallDeferred();

    // As tall as the parts (nothing scrolls); the first RowsInside rows inside the card, the rest below it
    private void Fit()
    {
        if(!IsInsideTree()) return;
        var parts = List.GetChildren().OfType<Control>().Where(part => part.Visible).ToList();
        if(!Engine.IsEditorHint()) Visible = parts.Count > 0;

        var content = List.GetCombinedMinimumSize().Y;
        Scroll.CustomMinimumSize = Scroll.CustomMinimumSize with { Y = Mathf.Ceil(content) };
        Scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Disabled;
        var total = GetCombinedMinimumSize().Y;
        var padding = total - content;
        var inside = Mathf.Min(total, padding + RowsHeight(parts, RowsInside));
        SetAnchor(Side.Top, 1);
        SetAnchor(Side.Bottom, 1);
        OffsetTop = -inside;
        OffsetBottom = total - inside;
    }

    // The height of the first `count` rows of the parts, with the space between them
    private float RowsHeight(IReadOnlyList<Control> parts, int count)
    {
        var separation = List is BoxContainer box ? box.GetThemeConstant("separation") : 0;
        var rows = parts.SelectMany(Rows).Take(count).ToList();
        return rows.Sum() + separation * Mathf.Max(0, rows.Count - 1);
    }

    // A text part's lines, a list part's rows, or the part as one row
    private static IEnumerable<float> Rows(Control part)
    {
        switch(part)
        {
            case RichTextLabel text when text.GetLineCount() > 0:
                var lineHeight = text.GetContentHeight() / (float)text.GetLineCount();
                return Enumerable.Repeat(lineHeight, text.GetLineCount());
            case VBoxContainer list when list.GetChildren().OfType<Control>().Any(row => row.Visible):
                return list.GetChildren().OfType<Control>().Where(row => row.Visible).Select(row => row.GetCombinedMinimumSize().Y);
            default:
                return [ part.GetCombinedMinimumSize().Y ];
        }
    }
}
