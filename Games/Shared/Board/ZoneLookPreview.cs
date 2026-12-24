using System.Linq;
using Godot;

/// <summary>
/// Editor only: a zone's highlight, its target block and a highlighted card's outline, all at once, so their colours can be
/// judged without a game. Zones add it while their PreviewHighlights is on; it has no owner, so it's never saved.
/// </summary>
[Tool]
public partial class ZoneLookPreview : Control
{
    // The card scene's own outline width, before the card is scaled
    const float CardOutlineWidth = 20;

    ZoneLook? look;
    Color? target;
    float cardScale;

    /// <summary>Shows, updates or removes the preview of <paramref name="zone"/>; a zone that is never targeted has no <paramref name="target"/>.</summary>
    public static void Render(Control zone, bool shown, ZoneLook? look, float cardScale, Color? target = null)
    {
        if(!EditorSample.Shows(zone)) return;
        // Found by type: a C# rebuild resets the zone's fields
        var preview = zone.GetChildren().OfType<ZoneLookPreview>().FirstOrDefault();
        if(!shown || look is null)
        {
            preview?.QueueFree();
            return;
        }
        if(preview is null)
        {
            preview = new ZoneLookPreview { Name = "HighlightPreview", MouseFilter = MouseFilterEnum.Ignore };
            zone.AddChild(preview);
            preview.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        preview.Follow(look);
        (preview.cardScale, preview.target) = (cardScale, target);
        preview.QueueRedraw();
    }

    public override void _ExitTree() => Follow(null);

    // Drawn again when the look's colours change
    private void Follow(ZoneLook? next)
    {
        if(look is not null) look.Changed -= QueueRedraw;
        look = next;
        if(look is not null) look.Changed += QueueRedraw;
    }

    public override void _Draw()
    {
        if(look is null) return;
        var zone = new Rect2(Vector2.Zero, Size);
        if(target is { } block) DrawRect(zone, block);
        DrawRect(zone.Grow(-look.HighlightWidth / 2), look.HighlightColor, filled: false, width: look.HighlightWidth);
        var size = SizeConstants.CardDefaultSize * cardScale;
        DrawRect(new Rect2((Size - size) / 2, size).Grow(-CardOutlineWidth * cardScale / 2), look.CardHighlightColor, filled: false, width: CardOutlineWidth * cardScale);
    }
}
