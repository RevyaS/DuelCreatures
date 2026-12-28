using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// The gifts marking a unit circle, a <see cref="BadgeScene"/> (GiftBadge) for each kind, on the circle's top right edge as seen on the
/// screen (%Turned turns with the board, %List holds them). They stay whichever unit is there. Put it over the circle, as big as it.
/// </summary>
public partial class GiftBadges : Control
{
    [Export] public PackedScene BadgeScene { get; set; } = null!;
    [Export] public GiftLooks Looks { get; set; } = null!;
    /// <summary>Seconds a badge takes to land on its circle.</summary>
    [Export(PropertyHint.Range, "0, 2, 0.05")] public float LandTime { get; set; } = 0.3f;
    /// <summary>How big it is as it comes, against its own size.</summary>
    [Export(PropertyHint.Range, "1, 6, 0.1")] public float LandFrom { get; set; } = 3;

    readonly Dictionary<GiftKind, GiftBadge> shown = [];

    /// <summary>Shows <paramref name="gifts"/>, how many of each kind. One added lands, when <paramref name="animate"/>.</summary>
    public void Show(IReadOnlyDictionary<GiftKind, int> gifts, bool animate)
    {
        var turned = GetNode<Control>("%Turned");
        turned.PivotOffset = turned.Size / 2;
        turned.Rotation = -GetGlobalTransform().Rotation;
        foreach(var gone in shown.Keys.Except(gifts.Keys).ToList())
        {
            shown[gone].QueueFree();
            shown.Remove(gone);
        }
        foreach(var (kind, count) in gifts)
        {
            if(!shown.TryGetValue(kind, out var badge))
            {
                shown[kind] = badge = BadgeScene.Instantiate<GiftBadge>();
                badge.Look = Looks.For(kind);
                badge.Count = 0;
                GetNode("%List").AddChild(badge);
            }
            if(badge.Count == count) continue;
            var added = count > badge.Count;
            badge.Count = count;
            if(added && animate) Land(badge);
        }
    }

    // The size around its own middle: the list may lay it out meanwhile, which only sets it back
    private void Land(GiftBadge badge)
    {
        if(LandTime <= 0) return;
        badge.PivotOffset = badge.GetCombinedMinimumSize() / 2;
        var landing = badge.CreateTween();
        landing.TweenProperty(badge, "scale", Vector2.One, LandTime).From(Vector2.One * LandFrom).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
    }
}
