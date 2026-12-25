using Godot;

/// <summary>
/// Keeps the ScrollContainer it's under gliding after a finger lets go while scrolling, and stops it at the next press:
/// what phones do. Whatever scrolls the container while it's pressed (its cards' GestureDetectors) needs to know nothing of it.
/// </summary>
[GlobalClass]
public partial class ScrollMomentum : Node
{
    /// <summary>How fast the glide slows down: the share of its speed lost in a second, roughly (e-based).</summary>
    [Export(PropertyHint.Range, "0.5, 20, 0.1, or_greater")] public float Friction { get; set; } = 3.5f;
    /// <summary>Pixels a second under which it stops.</summary>
    [Export(PropertyHint.Range, "1, 500, 1, or_greater")] public float StopSpeed { get; set; } = 40;
    [Export(PropertyHint.Range, "100, 20000, 100, or_greater")] public float MaxSpeed { get; set; } = 6000;
    /// <summary>How quickly the measured speed follows the finger: higher forgets sooner, so a finger held still before letting go stops it.</summary>
    [Export(PropertyHint.Range, "1, 60, 1, or_greater")] public float Following { get; set; } = 18;

    ScrollContainer scroll = null!;
    bool pressed;
    Vector2 speed, last, position;

    private Vector2 Scrolled => new(scroll.ScrollHorizontal, scroll.ScrollVertical);

    public override void _Ready()
    {
        scroll = GetParent<ScrollContainer>();
        SetProcess(false);
    }

    public override void _Input(InputEvent e)
    {
        if(e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button) return;
        if(button.Pressed)
        {
            pressed = scroll.IsVisibleInTree() && scroll.GetGlobalRect().HasPoint(button.GlobalPosition);
            speed = Vector2.Zero;
            last = Scrolled;
            SetProcess(pressed);
        }
        else if(pressed)
        {
            pressed = false;
            position = Scrolled;
            speed = speed.LimitLength(MaxSpeed);
        }
    }

    public override void _Process(double delta)
    {
        var time = (float)delta;
        if(time <= 0) return;
        if(pressed)
        {
            speed = speed.Lerp((Scrolled - last) / time, 1 - Mathf.Exp(-Following * time));
            last = Scrolled;
            return;
        }

        position += speed * time;
        speed *= Mathf.Exp(-Friction * time);
        (scroll.ScrollHorizontal, scroll.ScrollVertical) = ((int)position.X, (int)position.Y);
        // At either end the container goes no further
        var atEnd = Scrolled.DistanceTo(position) > 2;
        if(atEnd || speed.Length() < StopSpeed) SetProcess(false);
    }
}
