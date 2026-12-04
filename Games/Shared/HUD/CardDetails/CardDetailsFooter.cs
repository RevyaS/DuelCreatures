using System.Linq;
using Godot;

/// <summary>
/// A panel of card detail parts that is only as tall as what they show: hidden when none of the parts in %List shows
/// anything, one row tall for one row, growing with each row up to <see cref="MaxShare"/> of its parent's height, then
/// scrolling (%Scroll, a ScrollContainer holding %List). Anchor it to its parent's bottom edge growing up, so it grows
/// from the bottom.
/// </summary>
[Tool]
public partial class CardDetailsFooter : PanelContainer
{
    /// <summary>The most of its parent's height it takes before its parts scroll.</summary>
    [Export(PropertyHint.Range, "0.1, 1.0, 0.01")] public float MaxShare { get; set; } = 0.6f;

    ScrollContainer? scroll;
    Control? list;
    // Looked up when used: in the editor, rebuilding the C# project resets these fields while the node stays ready
    ScrollContainer Scroll => scroll ??= GetNode<ScrollContainer>("%Scroll");
    Control List => list ??= GetNode<Control>("%List");

    public override void _Ready()
    {
        List.MinimumSizeChanged += Fit;
        List.ChildOrderChanged += Fit;
        foreach(var part in List.GetChildren().OfType<CanvasItem>()) part.VisibilityChanged += Fit;
        Fit();
    }

    // As tall as the parts, up to MaxShare of the parent; hidden with nothing to show (the editor keeps it showing)
    private void Fit()
    {
        if(!IsInsideTree()) return;
        var showsAny = List.GetChildren().OfType<Control>().Any(part => part.Visible);
        if(!Engine.IsEditorHint()) Visible = showsAny;
        var most = GetParent() is Control parent ? parent.Size.Y * MaxShare : float.MaxValue;
        var height = Mathf.Min(List.GetCombinedMinimumSize().Y, most);
        Scroll.CustomMinimumSize = Scroll.CustomMinimumSize with { Y = Mathf.Ceil(height) };
        // Shrinks back when the parts do: a container keeps its size otherwise
        Size = Size with { Y = 0 };
    }
}
