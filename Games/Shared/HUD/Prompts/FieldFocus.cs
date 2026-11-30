using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Marks the rect of an input screen the field is enlarged into. <see cref="Focus"/> scales and moves the real board
/// view so the given play areas fill this rect (centered, keeping their shape), and <see cref="Release"/> puts it back.
/// The board itself is transformed, not a copy and not a play area inside it: its zones, highlights, badges, drops and
/// taps stay the ones the input layer already uses, and whatever works from global positions (aim lines, card flights,
/// drops) follows. Containers lay their children out again at will, so the board's root is moved, which no container
/// holds. Put it on a Control of the screen's layout that lets presses through; the screen covers the rest of the board.
/// The rect the board is fitted into is this one less its margins (set by the screen), outlined in the editor.
/// </summary>
[Tool]
public partial class FieldFocus : Control
{
    Control? board;
    Vector2 savedPosition, savedScale, savedPivot;
    float zoom = 1f;
    float marginTop, marginBottom, marginSides;
    Color outlineColor = new(1f, 0.85f, 0.2f, 0.8f);

    /// <summary>
    /// How much more than fitting the board is enlarged: 1 fits the play areas into the rect; more zooms in on the offered
    /// spaces, cropping the rest of the play areas (the board still covers the rect where it can).
    /// </summary>
    public float Zoom { get => zoom; set => zoom = Mathf.Max(value, 0.1f); }
    /// <summary>Space kept free inside this rect, above the fitted board.</summary>
    public float MarginTop { get => marginTop; set { marginTop = value; QueueRedraw(); } }
    /// <summary>Space kept free inside this rect, below the fitted board.</summary>
    public float MarginBottom { get => marginBottom; set { marginBottom = value; QueueRedraw(); } }
    /// <summary>Space kept free inside this rect, left and right of the fitted board.</summary>
    public float MarginSides { get => marginSides; set { marginSides = value; QueueRedraw(); } }
    /// <summary>Outlines the fitted rect while the game runs too (it's always outlined in the editor).</summary>
    public bool ShowFitRect { get => showFitRect; set { showFitRect = value; QueueRedraw(); } }
    bool showFitRect;
    /// <summary>The fitted rect's outline colour.</summary>
    [Export] public Color OutlineColor { get => outlineColor; set { outlineColor = value; QueueRedraw(); } }

    /// <summary>
    /// Where a zoom above 1 is centred, as a fraction of the focused play areas (0,0 their top left, 0.5,0.5 their middle,
    /// 1,1 their bottom right); null centres on the offered spaces.
    /// </summary>
    public Vector2? ZoomCenter { get; set; }

    public bool IsFocused => board is not null;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        if(Engine.IsEditorHint() || ShowFitRect) DrawRect(FitRect, OutlineColor, filled: false, width: 2f);
    }

    // This rect less the margins, in its own coordinates
    Rect2 FitRect => new(new Vector2(MarginSides, MarginTop), new Vector2(Mathf.Max(Size.X - 2 * MarginSides, 1f), Mathf.Max(Size.Y - MarginTop - MarginBottom, 1f)));

    /// <summary>
    /// Enlarges <paramref name="boardRoot"/> so that <paramref name="areas"/> (nodes inside it) fill the fitted rect; with a
    /// <see cref="Zoom"/> above 1, centred on <paramref name="spaces"/> (the offered spaces' views) where the areas allow.
    /// </summary>
    public void Focus(Control boardRoot, IReadOnlyCollection<Control> areas, IReadOnlyCollection<Control>? spaces = null)
    {
        if(areas.Count == 0) throw new ArgumentException($"{GetPath()}: nothing to focus on", nameof(areas));
        Release();

        // The areas' bounds in the board's own coordinates (rotations included, e.g. the far side's play area)
        var toBoard = boardRoot.GetGlobalTransform().AffineInverse();
        var bounds = BoundsOf(areas.SelectMany(area => Corners(area).Select(corner => toBoard * corner)));
        if(bounds.Size.X <= 0 || bounds.Size.Y <= 0) return;

        // This rect in the coordinates the board is placed in
        var parent = boardRoot.GetParent() as CanvasItem
            ?? throw new InvalidOperationException($"{boardRoot.GetPath()} has no parent to be placed in");
        var toParent = parent.GetGlobalTransform().AffineInverse();
        var fit = FitRect;
        var target = BoundsOf(Corners(this, fit).Select(corner => toParent * corner));

        board = boardRoot;
        savedPosition = boardRoot.Position;
        savedScale = boardRoot.Scale;
        savedPivot = boardRoot.PivotOffset;

        var scale = Mathf.Min(target.Size.X / bounds.Size.X, target.Size.Y / bounds.Size.Y) * Zoom;
        boardRoot.PivotOffset = Vector2.Zero;
        boardRoot.Scale = new Vector2(scale, scale);
        var center = bounds.GetCenter();
        if(Zoom > 1f && (ZoomCenter is not null || spaces is { Count: > 0 }))
        {
            // On the chosen point or the spaces, but not past the areas' edges where the areas are larger than the rect
            center = ZoomCenter is { } fraction
                ? bounds.Position + bounds.Size * fraction
                : BoundsOf(spaces!.SelectMany(space => Corners(space).Select(corner => toBoard * corner))).GetCenter();
            center = new Vector2(Clamp(center.X, bounds.Position.X, bounds.End.X, target.Size.X / scale),
                Clamp(center.Y, bounds.Position.Y, bounds.End.Y, target.Size.Y / scale));
        }
        boardRoot.Position = target.GetCenter() - center * scale;
    }

    /// <summary>Puts the board back as it was.</summary>
    public void Release()
    {
        if(board is null) return;
        if(IsInstanceValid(board))
        {
            board.PivotOffset = savedPivot;
            board.Scale = savedScale;
            board.Position = savedPosition;
        }
        board = null;
    }

    public override void _ExitTree() => Release();

    // A centre on one axis keeping a view of `visible` inside [start, end] when it fits, else the middle
    private static float Clamp(float center, float start, float end, float visible)
        => end - start <= visible ? (start + end) / 2 : Mathf.Clamp(center, start + visible / 2, end - visible / 2);

    private static IEnumerable<Vector2> Corners(Control control) => Corners(control, new Rect2(Vector2.Zero, control.Size));

    private static IEnumerable<Vector2> Corners(Control control, Rect2 rect)
    {
        var transform = control.GetGlobalTransform();
        return [ transform * rect.Position, transform * new Vector2(rect.End.X, rect.Position.Y), transform * rect.End, transform * new Vector2(rect.Position.X, rect.End.Y) ];
    }

    private static Rect2 BoundsOf(IEnumerable<Vector2> points)
    {
        var list = points.ToList();
        var rect = new Rect2(list[0], Vector2.Zero);
        foreach(var point in list.Skip(1)) rect = rect.Expand(point);
        return rect;
    }
}
