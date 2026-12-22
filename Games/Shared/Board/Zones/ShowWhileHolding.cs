using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Put under a zone view (CardSlot, CardLineStaticBound, ...): the zone shows only while it holds cards, e.g. a check zone or a
/// damage zone that is needed only during its step. While empty it is see-through and lets clicks through, but keeps its
/// size and place, so cards still fly to the right spot.
/// </summary>
public partial class ShowWhileHolding : Node
{
    /// <summary>Seconds to fade in or out.</summary>
    [Export] public float FadeTime { get; set; } = 0.15f;

    Control zone = null!;
    // The mouse filters the zone's controls had before it hid, given back when it shows again
    readonly Dictionary<Control, Control.MouseFilterEnum> filters = [];
    bool shown = true;
    Tween? fade;

    public override void _Ready()
    {
        if(GetParent() is not IZoneView view || GetParent() is not Control control)
            throw new System.InvalidOperationException($"{GetPath()}: put {nameof(ShowWhileHolding)} directly under a zone view");
        zone = control;
        view.Presented += content => Show(content.Count > 0);
        Show(false, instant: true);
    }

    private void Show(bool show, bool instant = false)
    {
        if(show == shown) return;
        shown = show;

        if(show)
        {
            foreach(var (control, filter) in filters)
                if(IsInstanceValid(control)) control.MouseFilter = filter;
            filters.Clear();
        }
        else
        {
            foreach(var control in zone.Descendants<Control>().Prepend(zone))
            {
                filters[control] = control.MouseFilter;
                control.MouseFilter = Control.MouseFilterEnum.Ignore;
            }
        }

        fade?.Kill();
        var alpha = show ? 1f : 0f;
        if(instant || FadeTime <= 0)
        {
            zone.Modulate = zone.Modulate with { A = alpha };
            return;
        }
        fade = zone.CreateTween();
        fade.TweenProperty(zone, "modulate:a", alpha, FadeTime);
    }
}
