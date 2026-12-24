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

    Color highlight, card;
    Color? target;
    float width, cardScale;

    /// <summary>Shows, updates or removes the preview of <paramref name="zone"/>; a zone that is never targeted has no <paramref name="target"/>.</summary>
    public static void Render(Control zone, bool shown, Color highlight, float width, Color card, float cardScale, Color? target = null)
    {
        if(!EditorSample.Shows(zone)) return;
        // Found by type: a C# rebuild resets the zone's fields
        var preview = zone.GetChildren().OfType<ZoneLookPreview>().FirstOrDefault();
        if(!shown)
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
        (preview.highlight, preview.width, preview.card, preview.cardScale, preview.target) = (highlight, width, card, cardScale, target);
        preview.QueueRedraw();
    }

    public override void _Draw()
    {
        var zone = new Rect2(Vector2.Zero, Size);
        if(target is { } block) DrawRect(zone, block);
        DrawRect(zone.Grow(-width / 2), highlight, filled: false, width: width);
        var size = SizeConstants.CardDefaultSize * cardScale;
        DrawRect(new Rect2((Size - size) / 2, size).Grow(-CardOutlineWidth * cardScale / 2), card, filled: false, width: CardOutlineWidth * cardScale);
    }
}
