using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Where card details go on an input screen: CardDetailsOverlay fits them into this rect instead of its own place. Two
/// showing at once is an error, as only one screen is up at a time. A collapsed screen has none.
/// <para>
/// Details without a size of their own (CardDetailsView.OwnBounds) take the space's width and, with
/// <see cref="FitsText"/>, only the height their text needs, at <see cref="Alignment"/>, so the rest stays clear.
/// </para>
/// </summary>
public partial class DetailsSpace : Control
{
    /// <summary>Details as tall as their text (up to the space's height); off, they fill the space.</summary>
    [Export] public bool FitsText { get; set; } = true;
    /// <summary>Where details shorter than the space sit in it.</summary>
    [Export] public VerticalAlignment Alignment { get; set; } = VerticalAlignment.Top;

    static readonly List<DetailsSpace> inTree = [];

    public override void _EnterTree() => inTree.Add(this);
    public override void _ExitTree() => inTree.Remove(this);

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    private bool InCollapsedLayer()
    {
        for(var node = GetParent(); node is not null; node = node.GetParent())
        {
            if(node is PromptLayer layer) return layer.IsCollapsed;
        }
        return false;
    }

    /// <summary>The details space of the screen showing now, or null with no screen up.</summary>
    public static DetailsSpace? Showing()
    {
        var showing = inTree.Where(space => space.IsVisibleInTree() && !space.InCollapsedLayer()).ToList();
        return showing.Count switch
        {
            0 => null,
            1 => showing[0],
            _ => throw new InvalidOperationException(
                $"{showing.Count} details spaces are showing at once ({string.Join(", ", showing.Select(space => space.GetPath()))}): only one input screen may be up"),
        };
    }
}
