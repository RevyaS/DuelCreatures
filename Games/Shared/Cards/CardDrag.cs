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
/// A drag that picks up more cards as it passes over them (e.g. DON!! cards given together): <paramref name="CardAt"/> gives
/// the one at a point that may join, or null. How many are carried shows on the dragged card, <paramref name="CountScale"/>
/// times the badge's designed size.
/// </summary>
public sealed record CardGathering(Func<Vector2, Card?> CardAt, float CountScale);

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
    // The cards picked up on the way (CardGathering), after the dragged one
    static readonly List<Card> gathered = [];
    static CardGathering? gathering;
    static SelectionBadge? count;
    static Vector2 lastPointer;

    /// <summary>How finely the way between two moves of the pointer is looked at for cards to gather, in pixels: a fast move skips none.</summary>
    const float GatherStep = 8;

    /// <summary>The cards being dropped, the dragged one first: only while a target takes the drop (ICardDropTarget.DropCard).</summary>
    public static IReadOnlyList<Card> Dropping { get; private set; } = [];

    /// <summary>Where the drag's pointer is, or was let go: a finger's place is the drag's, not the mouse's.</summary>
    public static Vector2 Pointer { get; private set; }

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

    /// <summary>Drags of <paramref name="gestures"/> carry the card <paramref name="card"/> gives when they start; none if it gives null.
    /// With <paramref name="gathers"/>, they pick up more cards on their way.</summary>
    public static void Follow(GestureDetector gestures, Func<Card?> card, Func<CardGathering?>? gathers = null)
    {
        gestures.DragStarted += position =>
        {
            if(card() is { } carried) Begin(carried, position, gathers?.Invoke());
        };
        gestures.DragMoved += Move;
        gestures.DragEnded += End;
        gestures.DragCancelled += Cancel;
    }

    public static void Begin(Card card, Vector2 pointer, CardGathering? gathers = null)
    {
        if(dragged is not null) Cancel();

        dragged = card;
        preview = CreatePreview(card);
        card.CurrentlyDragged = true;
        gathering = gathers;
        lastPointer = pointer;
        Move(pointer);
    }

    public static void Move(Vector2 pointer)
    {
        if(dragged is null || preview is null) return;

        Pointer = pointer;
        var size = SizeConstants.CardDefaultSize * preview.Scale;
        preview.Position = pointer - size / 2;
        Gather(pointer);
        SetHovered(FindTarget(dragged, pointer));
    }

    public static void End(Vector2 pointer)
    {
        if(dragged is null) return;

        Pointer = pointer;
        var card = dragged;
        var target = FindTarget(card, pointer);
        IReadOnlyList<Card> carried = [ card, ..gathered ];
        Finish();

        if(target is null)
        {
            Return(carried);
            return;
        }
        Dropping = carried;
        try
        {
            target.DropCard(card);
        }
        finally
        {
            Dropping = [];
        }
    }

    public static void Cancel()
    {
        if(dragged is null) return;

        IReadOnlyList<Card> carried = [ dragged, ..gathered ];
        Finish();
        Return(carried);
    }

    // They show again where they were
    private static void Return(IReadOnlyList<Card> cards)
    {
        foreach(var card in cards)
        {
            if(GodotObject.IsInstanceValid(card)) card.CurrentlyDragged = false;
        }
    }

    // Picks up the cards between the last pointer and this one, counted on the preview
    private static void Gather(Vector2 pointer)
    {
        if(gathering is null || dragged is null || preview is null) return;
        var steps = Mathf.Max(1, Mathf.CeilToInt(lastPointer.DistanceTo(pointer) / GatherStep));
        for(int i = 1; i <= steps; i++)
        {
            if(gathering.CardAt(lastPointer.Lerp(pointer, (float)i / steps)) is not { } card) continue;
            if(ReferenceEquals(card, dragged) || gathered.Contains(card)) continue;
            card.CurrentlyDragged = true;
            gathered.Add(card);
        }
        lastPointer = pointer;
        if(gathered.Count == 0) return;
        if(count is null)
        {
            count = SelectionBadge.Create();
            preview.AddChild(count);
            count.IgnoreMouse();
            count.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            count.BadgeScale = gathering.CountScale;
        }
        count.Text = $"x{gathered.Count + 1}";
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
        // Freed with the preview it's on
        count = null;
        dragged = null;
        gathering = null;
        gathered.Clear();
    }
}
