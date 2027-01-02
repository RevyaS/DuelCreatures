using System;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// What input shows on a zone, the same for every zone view (each holds one): its highlight and which cards are outlined, the
/// block of a target, its pick number, the tag of a selected card, and the regions a dragged card can be dropped on. None of it takes the mouse.
/// </summary>
public sealed class ZoneMarks
{
    readonly Control zone;
    readonly ZoneLook look;
    readonly ReferenceRect highlight;
    Func<CardBase, bool>? highlightedCards;
    ColorRect? targetBlock;
    SelectionBadge? pickNumber;
    SelectionBadge? selectedTag;
    DropChoicesOverlay? drops;

    /// <summary>A card was dropped on the zone, on the choice's region, onto one of its cards when it tells which.</summary>
    public event Action<CardBase, DropChoice, CardBase?>? CardDropped;

    public ZoneMarks(Control zone, ZoneLook? look)
    {
        this.zone = zone;
        this.look = look ?? throw new InvalidOperationException($"{zone.GetPath()}: set its {nameof(ZoneLook)} (ZoneLook.tres)");
        // Just inside the zone's edges, above its content
        highlight = new ReferenceRect
        {
            Name = "Highlight",
            EditorOnly = false,
            BorderColor = look.HighlightColor,
            BorderWidth = look.HighlightWidth,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        zone.AddChild(highlight);
        // A ReferenceRect draws its border half outside itself
        highlight.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, margin: Mathf.CeilToInt(look.HighlightWidth / 2));
    }

    /// <summary>Highlights the zone itself, and says which cards <see cref="OutlineOf"/> outlines (none when null).</summary>
    public void Highlight(bool shown, Func<CardBase, bool>? cards)
    {
        highlight.Visible = shown;
        highlightedCards = cards;
    }

    /// <summary>The outline <paramref name="card"/> has now; null for none.</summary>
    public Color? OutlineOf(CardBase card) => highlightedCards?.Invoke(card) == true ? look.CardHighlightColor : null;

    /// <summary>Shows or hides the block marking the zone as targeted (e.g. the monster an attack would hit).</summary>
    public void ShowTargeted(bool targeted, Color color)
    {
        if(targetBlock is null)
        {
            if(!targeted) return;
            // In a plain control: a zone that's a container would stretch the block over all of itself
            var over = new Control { Name = "TargetOver", MouseFilter = Control.MouseFilterEnum.Ignore };
            zone.AddChild(over);
            over.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            targetBlock = new ColorRect { Name = "Target", Color = color, MouseFilter = Control.MouseFilterEnum.Ignore };
            over.AddChild(targetBlock);
        }
        targetBlock.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        targetBlock.Visible = targeted;
    }

    /// <summary>Shows the block over one card of the zone, at <paramref name="card"/> (global), or hides it when null.</summary>
    public void ShowTargetedCard(Rect2? card, Color color)
    {
        ShowTargeted(card is not null, color);
        if(card is not { } at || targetBlock is null) return;
        var local = zone.GetGlobalTransform().AffineInverse() * at;
        targetBlock.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        targetBlock.Position = local.Position;
        targetBlock.Size = local.Size;
    }

    /// <summary>
    /// Shows which pick the zone was, or nothing when null, in the badge the input views number their cards with: it covers
    /// the zone and its scene places the number.
    /// </summary>
    public void ShowPickNumber(int? number)
    {
        if(pickNumber is null)
        {
            if(number is null) return;
            pickNumber = SelectionBadge.Create();
            pickNumber.Name = "PickNumber";
            zone.AddChild(pickNumber);
            pickNumber.IgnoreMouse();
            pickNumber.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        pickNumber.Number = number;
    }

    /// <summary>Tags <paramref name="card"/>, one of the zone's, with <paramref name="text"/> in its middle; no tag when null.</summary>
    public void ShowSelected(Card? card, string text)
    {
        if(card is null)
        {
            // It keeps its text: cleared while hidden, the badge comes back at the size of an empty one
            selectedTag?.Hide();
            return;
        }
        if(selectedTag is null)
        {
            // In a plain control: a zone that's a container would stretch the tag over all of itself
            var over = new Control { Name = "SelectedOver", MouseFilter = Control.MouseFilterEnum.Ignore };
            zone.AddChild(over);
            over.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            selectedTag = SelectionBadge.Create();
            selectedTag.Name = "Selected";
            over.AddChild(selectedTag);
            selectedTag.IgnoreMouse();
        }
        selectedTag.Text = text;
        // The middle of the card, also when it lies sideways
        var toZone = zone.GetGlobalTransform().AffineInverse() * card.GetGlobalTransform();
        selectedTag.Position = toZone * (card.Size / 2) - selectedTag.Size / 2;
        selectedTag.FitWidth(card.Size.X * toZone.Scale.X * look.SelectedTagWidth);
    }

    /// <summary>Takes dropped cards as <paramref name="offer"/> says (none when null), reported by <see cref="CardDropped"/>.</summary>
    public void OfferDrop(DropOffer? offer)
    {
        if(drops is null)
        {
            if(offer is null) return;
            drops = DropChoicesOverlay.For(zone);
            drops.Dropped += (card, choice, onto) => CardDropped?.Invoke(card, choice, onto);
        }
        drops.Offer(offer);
    }
}
