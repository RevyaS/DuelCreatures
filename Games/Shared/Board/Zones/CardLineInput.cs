using System;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// The input a card line bound to an ArC zone takes, the same for CardLineStaticBound and CardLineDynamicBound (which
/// can't share a base class: each is its layout's subclass): its highlight, dragging cards out, dropping cards on it,
/// and taps on its cards. The line passes on what it raises as its own IZoneView events.
/// </summary>
public sealed class CardLineInput
{
    readonly CardLine line;
    readonly ReferenceRect highlight;
    readonly Color cardHighlight;
    DropChoicesOverlay? drops;

    public event Action<CardBase>? Clicked;
    public event Action<CardBase>? LongPressed;
    public event Action<CardBase, DropChoice, CardBase?>? Dropped;

    public CardLineInput(CardLine line, Color highlightColor, float highlightWidth, Color cardHighlight)
    {
        this.line = line;
        this.cardHighlight = cardHighlight;
        highlight = ZoneInput.AddHighlight(line, highlightColor, highlightWidth);
        line.CardPressed += node =>
        {
            if(node.CurrentCard is { } card) Clicked?.Invoke(card);
        };
        line.CardLongPressed += node =>
        {
            if(node.CurrentCard is { } card) LongPressed?.Invoke(card);
        };
    }

    public void SetDraggable(Func<CardBase, bool>? cards)
    {
        line.CanDragCard = cards is null ? null : node => node.CurrentCard is { } card && cards(card);
        line.Draggable = cards is not null;
    }

    public void OfferDrop(DropOffer? offer)
    {
        if(offer is null && drops is null) return;
        if(drops is null)
        {
            drops = DropChoicesOverlay.For(line);
            drops.Dropped += (card, choice, onto) => Dropped?.Invoke(card, choice, onto);
        }
        drops.Offer(offer);
    }

    // Only a zone of one card swipes or is aimed from
    public void SetGestures(bool swipes, bool aims)
    {
        if(swipes || aims) throw new NotSupportedException($"{line.GetPath()} ({line.GetType().Name}) doesn't take swipes or aims; only CardSlot and CardBox do");
    }

    public void SetHighlight(bool zone, Func<CardBase, bool>? cards)
    {
        highlight.Visible = zone;
        line.OutlineCard = cards is null ? null : node => node.CurrentCard is { } card && cards(card) ? cardHighlight : null;
        line.Refresh();
    }
}
