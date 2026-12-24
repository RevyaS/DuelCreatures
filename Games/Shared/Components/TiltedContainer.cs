using Godot;

/// <summary>
/// Holds one child tilted by any angle, partly past one side of itself: a pile on the edge of the screen, where a corner
/// of it is enough to see and press. It asks for the width of the part that shows, and no height (the child is centred
/// in whatever height it gets), so tilted piles can stand closer together than they are tall.
/// Quarter turns that take their whole space: <see cref="QuarterTurnContainer"/>.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://Assets/Icons/Control.svg")]
public partial class TiltedContainer : Container
{
    [Export(PropertyHint.Range, "-180, 180, 1")]
    public float Tilt { get; set { field = value; Refresh(); } } = 45;

    /// <summary>How much of the tilted child's width stays inside: 1 shows all of it, 0.5 half.</summary>
    [Export(PropertyHint.Range, "0.1, 1, 0.01")]
    public float Shown { get; set { field = value; Refresh(); } } = 1;

    /// <summary>The rest goes past the left side; otherwise past the right.</summary>
    [Export] public bool PastLeft { get; set { field = value; Refresh(); } }

    private void Refresh()
    {
        UpdateMinimumSize();
        QueueSort();
    }

    Control? Child
    {
        get
        {
            foreach(var child in GetChildren())
            {
                if(child is Control { Visible: true } control && !control.IsSetAsTopLevel()) return control;
            }
            return null;
        }
    }

    // The width the child takes once tilted
    private float TiltedWidth(Vector2 size)
    {
        var tilt = Mathf.DegToRad(Tilt);
        return size.X * Mathf.Abs(Mathf.Cos(tilt)) + size.Y * Mathf.Abs(Mathf.Sin(tilt));
    }

    public override Vector2 _GetMinimumSize()
        => Child is { } child ? new(Mathf.Round(TiltedWidth(child.GetCombinedMinimumSize()) * Shown), 0) : Vector2.Zero;

    public override void _Notification(int what)
    {
        if(what != NotificationSortChildren || Child is not { } child) return;

        var size = child.GetCombinedMinimumSize();
        var half = TiltedWidth(size) / 2;
        var center = new Vector2(PastLeft ? Size.X - half : half, Size.Y / 2);
        FitChildInRect(child, new Rect2(center - size / 2, size));
        // After fitting, which resets the rotation
        child.PivotOffset = size / 2;
        child.Rotation = Mathf.DegToRad(Tilt);
    }
}
