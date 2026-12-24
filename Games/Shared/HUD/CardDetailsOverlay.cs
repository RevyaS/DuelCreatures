using System;
using System.Linq;
using Godot;

/// <summary>
/// A full-screen layer showing the first CardDetailsView under it over the board, closed by a press outside the details,
/// or showing the card pressed there instead (<see cref="Look"/>). They slide in from the left as they open.
/// While an input view is up, the details go into its DetailsSpace, presses go through to the screen, and they close
/// with it; collapsing the screen or bringing it back closes them too. With <see cref="ClosesOnPressOutside"/> off (a
/// board that leaves the details their own space, e.g. YuGiOh's), they stay until hidden or replaced.
/// </summary>
public partial class CardDetailsOverlay : Control
{
    /// <summary>Over the board, a press outside the details closes them (and is taken). Off: presses reach the board.</summary>
    [Export] public bool ClosesOnPressOutside { get; set; } = true;

    [ExportGroup("Slide in")]
    /// <summary>Seconds the details take to slide in from the left as they open; 0: they're just there.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01, or_greater")] public float SlideTime { get; set; } = 0.2f;
    [Export] public Tween.TransitionType SlideTransition { get; set; } = Tween.TransitionType.Cubic;
    [Export] public Tween.EaseType SlideEase { get; set; } = Tween.EaseType.Out;

    /// <summary>
    /// Asked on a press outside the details, with where it was (global): shows what's there in these details and returns
    /// true, or returns false and they close. The press itself reaches nothing under them.
    /// </summary>
    public Func<Vector2, bool>? Look { get; set; }

    Tween? sliding;

    CardDetailsView details = null!;
    // Where the scene puts the details (anchors, then offsets: left, top, right, bottom)
    float[] homeAnchors = null!;
    float[] homeOffsets = null!;

    /// <summary>The details shown here (e.g. to use their skill text interpreter, or to let a card list leave them clickable).</summary>
    public CardDetailsView Details => details;

    public override void _Ready()
    {
        details = GetChildren().OfType<CardDetailsView>().FirstOrDefault()
            ?? throw new InvalidOperationException($"{GetPath()}: put the game's card details scene (a {nameof(CardDetailsView)}) under the {nameof(CardDetailsOverlay)}");
        homeAnchors = [ details.AnchorLeft, details.AnchorTop, details.AnchorRight, details.AnchorBottom ];
        homeOffsets = [ details.OffsetLeft, details.OffsetTop, details.OffsetRight, details.OffsetBottom ];
    }

    public override void _EnterTree()
    {
        InputView.CurrentChanged += OnViewChanged;
        PromptLayer.AnyCollapsedChanged += Hide;
    }

    public override void _ExitTree()
    {
        InputView.CurrentChanged -= OnViewChanged;
        PromptLayer.AnyCollapsedChanged -= Hide;
    }

    // Details shown on a screen go with it
    private void OnViewChanged()
    {
        if(inView && InputView.Current is null) Hide();
    }

    bool inView;

    // On a screen, a press outside the details closes them and still reaches the screen (a tap on another card then
    // shows that one's details)
    public override void _Input(InputEvent e)
    {
        if(!inView || !Visible || !ZoneInput.IsClick(e)) return;
        var position = e is InputEventScreenTouch touch ? touch.Position : GetGlobalMousePosition();
        if(!Holds(position)) Hide();
    }

    // On the details, or on one of their buttons shown outside them (e.g. Activate, below the panel)
    private bool Holds(Vector2 position)
        => details.GetGlobalRect().HasPoint(position)
            || details.Descendants<BaseButton>().Any(button => button.IsVisibleInTree() && button.GetGlobalRect().HasPoint(position));

    public void Show(CardDetail detail)
    {
        // Another card's details take the place of those shown, where they are
        var opens = !IsVisibleInTree() || !details.Visible || details.Current is null;
        EndSlide();
        details.Show(detail);
        Place(DetailsSpace.Showing());
        Show();
        MoveToFront();
        if(opens) SlideIn();
    }

    // The whole layer moves: the details' own edges may still be set while they slide (FitToText)
    private void SlideIn()
    {
        if(SlideTime <= 0) return;
        // Just out of sight, with what they draw outside themselves
        var width = details.OwnBounds is { } bounds ? Mathf.Max(details.Size.X, bounds.End.X) : details.Size.X;
        Position = new(-Mathf.Max(0, details.Position.X + width * details.Scale.X), 0);
        sliding = CreateTween();
        sliding.TweenProperty(this, "position:x", 0f, SlideTime).SetTrans(SlideTransition).SetEase(SlideEase);
    }

    private void EndSlide()
    {
        sliding?.Kill();
        sliding = null;
        Position = Vector2.Zero;
    }

    // Into the input view's details space, or where the scene puts them with no screen up
    private void Place(DetailsSpace? space)
    {
        placing++;
        inView = space is not null;
        // Over the board, a press anywhere else closes them; on a screen, presses reach the screen
        MouseFilter = inView || !ClosesOnPressOutside ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
        details.Scale = Vector2.One;
        if(space is null)
        {
            SetEdges(details, homeAnchors, homeOffsets);
            return;
        }
        var toLocal = GetGlobalTransform().AffineInverse();
        var rect = space.GetGlobalRect();
        var topLeft = toLocal * rect.Position;
        var bottomRight = toLocal * rect.End;
        if(details.OwnBounds is { } bounds && bounds.Size.X > 0 && bounds.Size.Y > 0)
        {
            // Their own size, centred in the space; shrunk to fit a smaller one, never enlarged (the text keeps its size)
            var room = bottomRight - topLeft;
            var scale = Mathf.Min(1, Mathf.Min(room.X / bounds.Size.X, room.Y / bounds.Size.Y));
            var at = topLeft + (room - bounds.Size * scale) / 2 - bounds.Position * scale;
            var size = details.Size;
            SetEdges(details, [ 0, 0, 0, 0 ], [ at.X, at.Y, at.X + size.X, at.Y + size.Y ]);
            details.Scale = Vector2.One * scale;
            return;
        }
        SetEdges(details, [ 0, 0, 0, 0 ], [ topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y ]);
        if(space.FitsText) FitToText(space, topLeft, bottomRight);
    }

    int placing;

    // Once laid out at the space's width (the text wraps then), only as tall as the text, up to the space's height
    private async void FitToText(DetailsSpace space, Vector2 topLeft, Vector2 bottomRight)
    {
        var placed = ++placing;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if(placed != placing || !inView || !IsInstanceValid(details)) return;
        var room = bottomRight.Y - topLeft.Y;
        var height = Mathf.Min(TextHeight(details), room);
        var top = space.Alignment switch
        {
            VerticalAlignment.Center => topLeft.Y + (room - height) / 2,
            VerticalAlignment.Bottom => bottomRight.Y - height,
            _ => topLeft.Y,
        };
        SetEdges(details, [ 0, 0, 0, 0 ], [ topLeft.X, top, bottomRight.X, top + height ]);
    }

    // The details' height with every scroll showing all it holds (a scroll's own minimum is only a floor)
    private static float TextHeight(Control details)
    {
        var height = details.GetCombinedMinimumSize().Y;
        foreach(var scroll in details.Descendants<ScrollContainer>().Where(scroll => scroll.IsVisibleInTree()))
        {
            var content = scroll.GetChildren().OfType<Control>().Where(child => child.Visible)
                .Select(child => child.GetCombinedMinimumSize().Y).DefaultIfEmpty(0).Max();
            height += Mathf.Max(0, content - scroll.GetCombinedMinimumSize().Y);
        }
        return height;
    }

    private static void SetEdges(Control control, float[] anchors, float[] offsets)
    {
        Side[] sides = [ Side.Left, Side.Top, Side.Right, Side.Bottom ];
        for(var i = 0; i < sides.Length; i++)
        {
            control.SetAnchor(sides[i], anchors[i]);
            control.SetOffset(sides[i], offsets[i]);
        }
    }

    // It takes the presses beside itself too, while it slides in
    public override bool _HasPoint(Vector2 point) => new Rect2(-Position, Size).HasPoint(point);

    // Presses on the details reach them; a press anywhere else shows the card there, or closes them
    public override void _GuiInput(InputEvent e)
    {
        if(e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press)
        {
            if(Look?.Invoke(GetGlobalTransform() * press.Position) != true) Hide();
            AcceptEvent();
        }
    }
}
