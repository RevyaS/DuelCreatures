using System.Linq;
using Godot;

// What zone views and screens do the same way with presses (what a zone shows for input is ZoneMarks)
public static class ZoneInput
{
    /// <summary>
    /// The zone's own controls (background, margins, card slot) pass clicks on to it instead of swallowing them, so the
    /// zone's _GuiInput sees clicks on its empty space. Cards keep theirs: a card click is the card's.
    /// </summary>
    public static void PassClicksToZone(Node zone)
    {
        foreach(var control in zone.Descendants(node => node is not CardBaseComponent).OfType<Control>())
        {
            if(control.MouseFilter == Control.MouseFilterEnum.Stop) control.MouseFilter = Control.MouseFilterEnum.Pass;
        }
    }

    public static bool IsClick(InputEvent input)
        => input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } or InputEventScreenTouch { Pressed: true };
}
