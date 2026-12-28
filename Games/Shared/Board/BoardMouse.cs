using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Keeps what's drawn around and over the zones from taking their presses, so a board can be designed without setting mouse
/// filters. Godot gives a press to the topmost control that doesn't ignore the mouse, even an invisible spacer, and Pass
/// only hands it to that control's parent, never to a zone beneath it.
/// </summary>
public static class BoardMouse
{
    /// <summary>
    /// Every control from <paramref name="layout"/> down that doesn't take input ignores the mouse. What does take it
    /// (<see cref="TakesInput"/>) keeps its own filter, and so does everything in it.
    /// </summary>
    public static void LetThrough(Node layout)
    {
        if(layout is Control control)
        {
            if(TakesInput(control)) return;
            control.MouseFilter = Control.MouseFilterEnum.Ignore;
        }
        LetThroughIn(layout);
    }

    /// <summary>The same for everything in <paramref name="parent"/>, but not itself (e.g. in a zone).</summary>
    public static void LetThroughIn(Node parent)
    {
        foreach(var child in parent.GetChildren()) LetThrough(child);
    }

    /// <summary>
    /// Whether <paramref name="control"/> is there to be pressed: a zone, a button or another of Godot's own inputs, or one
    /// whose input something handles (its script's _GuiInput, a GestureDetector in it).
    /// </summary>
    public static bool TakesInput(Control control)
        => control is IZoneView or BaseButton or ScrollContainer or Slider or LineEdit or TextEdit or ItemList or Tree
            || control.GetSignalConnectionList(Control.SignalName.GuiInput).Count > 0
            || control.GetType().GetMethod(nameof(Control._GuiInput))!.DeclaringType!.Assembly != typeof(Control).Assembly;

    /// <summary>The controls in <paramref name="screen"/> that can take a press now, a later one above an earlier one.</summary>
    public static IReadOnlyList<Control> Pressable(Node screen) => screen.Descendants<Control>()
        .Where(control => control.GetMouseFilterWithOverride() != Control.MouseFilterEnum.Ignore && control.IsVisibleInTree())
        .ToList();

    /// <summary>
    /// The zones among <paramref name="pressable"/> that something else covers: a press on their middle goes to it. Only
    /// meaningful once the containers placed everything. What a <see cref="FoldingHand"/> covers isn't one: it folds away.
    /// </summary>
    public static IReadOnlyList<CoveredZone> Covered(IReadOnlyList<Control> pressable)
    {
        List<CoveredZone> covered = [];
        foreach(var zone in pressable.Where(control => control is IZoneView && control.IsVisibleInTree()))
        {
            var top = UnderPointer.Find(pressable, zone.GetGlobalTransform() * (zone.Size / 2));
            if(top is not null && top != zone && !zone.IsAncestorOf(top) && !FoldsAway(top)) covered.Add(new(zone, top));
        }
        return covered;
    }

    private static bool FoldsAway(Control control) => TreeDependencies.FindAncestor<Node, FoldingHand>(control, node => node.GetParent()) is { AlwaysFolded: false };
}

/// <summary>A zone that can't be pressed in its middle, since <paramref name="By"/> is above it there.</summary>
public sealed record CoveredZone(Control Zone, Control By)
{
    public string Describe() => $"{By.GetPath()} covers {Zone.GetPath()} and takes its presses: move it, or set its mouse filter to Ignore if it's only drawn";
}
