using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Marks where card details go on an input screen: while the screen shows it, CardDetailsOverlay fits its details into
/// this rect instead of its own place. Only one screen is up at a time, so two showing at once is an error. Put it in a
/// screen's layout (DetailsSpace.tscn); it shows nothing itself and lets presses through. A screen collapsed to look at
/// the board has no details space: details then show where they do over the board.
/// <para>
/// Details without a size of their own (CardDetailsView.OwnBounds) take the space's width and, with
/// <see cref="FitsText"/>, only the height their text needs (up to the space's), at <see cref="Alignment"/>: the rest
/// of the space stays clear (e.g. the board under a chain prompt).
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
