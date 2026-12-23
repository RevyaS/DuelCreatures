using System;
using System.Collections.Generic;
using Godot;

/// <summary>Somewhere a dragged card can be dropped. Found by position, so it never has to catch the mouse.</summary>
public interface ICardDropTarget
{
    /// <summary>The area a drop lands in (hit-tested, rotation and scale included).</summary>
    Control DropRegion { get; }
    bool AcceptsCard(Card card);
    void DropCard(Card card);
    /// <summary>A card it accepts is being dragged over it (true) or left it (false).</summary>
    void SetCardHovering(bool hovering);
}

/// <summary>
/// The card being dragged. A copy follows the pointer above everything, and the drop goes to the topmost
/// registered <see cref="ICardDropTarget"/> under the pointer that accepts it. Drags are started by the
/// control that recognized the gesture (a card's CardInput, or e.g. the unit circle holding it).
/// </summary>
public static class CardDrag
{
    static readonly List<ICardDropTarget> targets = [];
    static Card? dragged;
    static Control? preview;
    static ICardDropTarget? hovered;

    public static bool IsDragging => dragged is not null;

    public static void Register(ICardDropTarget target)
    {
        if(!targets.Contains(target)) targets.Add(target);
    }

    public static void Unregister(ICardDropTarget target)
    {
        targets.Remove(target);
        if(ReferenceEquals(hovered, target)) hovered = null;
    }

    /// <summary>Drags of <paramref name="gestures"/> carry the card <paramref name="card"/> gives when they start; none if it gives null.</summary>
    public static void Follow(GestureDetector gestures, Func<Card?> card)
    {
        gestures.DragStarted += position =>
        {
            if(card() is { } carried) Begin(carried, position);
        };
        gestures.DragMoved += Move;
        gestures.DragEnded += End;
        gestures.DragCancelled += Cancel;
    }

    public static void Begin(Card card, Vector2 pointer)
    {
        if(dragged is not null) Cancel();

        dragged = card;
        preview = CreatePreview(card);
        card.CurrentlyDragged = true;
        Move(pointer);
    }

    public static void Move(Vector2 pointer)
    {
        if(dragged is null || preview is null) return;

        var size = SizeConstants.CardDefaultSize * preview.Scale;
        preview.Position = pointer - size / 2;
        SetHovered(FindTarget(dragged, pointer));
    }

    public static void End(Vector2 pointer)
    {
        if(dragged is null) return;

        var card = dragged;
        var target = FindTarget(card, pointer);
        Finish();

        if(target is not null)
        {
            target.DropCard(card);
        }
        else
        {
            card.CurrentlyDragged = false;
        }
    }

    public static void Cancel()
    {
        if(dragged is null) return;

        var card = dragged;
        Finish();
        if(GodotObject.IsInstanceValid(card))
        {
            card.CurrentlyDragged = false;
        }
    }

    // The topmost (latest in the tree) visible target under the pointer that takes the card
    private static ICardDropTarget? FindTarget(Card card, Vector2 pointer)
    {
        ICardDropTarget? found = null;
        foreach(var target in targets)
        {
            var region = target.DropRegion;
            if(!GodotObject.IsInstanceValid(region) || !UnderPointer.Contains(region, pointer)) continue;
            if(!target.AcceptsCard(card)) continue;
            if(found is null || region.IsGreaterThan(found.DropRegion)) found = target;
        }
        return found;
    }

    private static void SetHovered(ICardDropTarget? target)
    {
        if(ReferenceEquals(hovered, target)) return;
        hovered?.SetCardHovering(false);
        hovered = target;
        hovered?.SetCardHovering(true);
    }

    private static Control CreatePreview(Card card)
    {
        var copy = card.CreateClone();
        // Above everything, at the size the card is shown at
        card.GetTree().Root.AddChild(copy);
        copy.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
        copy.PivotOffset = Vector2.Zero;
        copy.Scale = card.GetGlobalTransform().Scale;
        copy.ZIndex = 100;
        return copy;
    }

    private static void Finish()
    {
        SetHovered(null);
        if(preview is not null && GodotObject.IsInstanceValid(preview)) preview.QueueFree();
        preview = null;
        dragged = null;
    }
}
