using System;
using System.Linq;
using Godot;

/// <summary>
/// A game's CardDetailsView shown over the board (e.g. Vanguard, whose board fills the screen): a full-screen layer
/// holding the details scene, shown with a card's details and hidden by a press anywhere outside them. Add it as a plain
/// Control in the input provider scene and put the game's details scene (a CardDetailsView, the first one under it is
/// used) under it, where details go over the board: no overlay scene per game. While an input screen is up, the
/// details are fitted into its DetailsSpace instead, and presses go through to the screen (a tap on another card shows
/// that one's details instead); they close with the screen. While the screen is collapsed to look at the board, details
/// show where they do over the board; collapsing or bringing the screen back closes the details shown. With <see cref="ClosesOnPressOutside"/> off (a board that
/// leaves the details a space of their own, e.g. YuGiOh's), the details stay over the board until hidden or replaced,
/// and presses elsewhere reach the board.
/// </summary>
public partial class CardDetailsOverlay : Control
{
    /// <summary>Over the board, a press outside the details closes them (and is taken). Off: presses reach the board.</summary>
    [Export] public bool ClosesOnPressOutside { get; set; } = true;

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
        InputScreen.CurrentChanged += OnScreenChanged;
        PromptLayer.AnyCollapsedChanged += Hide;
    }

    public override void _ExitTree()
    {
        InputScreen.CurrentChanged -= OnScreenChanged;
        PromptLayer.AnyCollapsedChanged -= Hide;
    }

    // Details shown on a screen go with it
    private void OnScreenChanged()
    {
        if(onScreen && InputScreen.Current is null) Hide();
    }

    bool onScreen;

    // On a screen, a press outside the details closes them and still reaches the screen (a tap on another card then
    // shows that one's details)
    public override void _Input(InputEvent e)
    {
        if(!onScreen || !Visible || !ZoneInput.IsClick(e)) return;
        var position = e is InputEventScreenTouch touch ? touch.Position : GetGlobalMousePosition();
        if(!Holds(position)) Hide();
    }

    // On the details, or on one of their buttons shown outside them (e.g. Activate, below the panel)
    private bool Holds(Vector2 position)
        => details.GetGlobalRect().HasPoint(position)
            || details.Descendants<BaseButton>().Any(button => button.IsVisibleInTree() && button.GetGlobalRect().HasPoint(position));

    public void Show(CardDetail detail)
    {
        details.Show(detail);
        Place(DetailsSpace.Showing());
        Show();
        MoveToFront();
    }

    // Into the input screen's details space, or where the scene puts them with no screen up
    private void Place(DetailsSpace? space)
    {
        placing++;
        onScreen = space is not null;
        // Over the board, a press anywhere else closes them; on a screen, presses reach the screen
        MouseFilter = onScreen || !ClosesOnPressOutside ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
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
        if(placed != placing || !onScreen || !IsInstanceValid(details)) return;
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

    // Presses on the details reach them; a press anywhere else closes the overlay
    public override void _GuiInput(InputEvent e)
    {
        if(e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Hide();
            AcceptEvent();
        }
    }
}
