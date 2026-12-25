using System;
using Godot;

/// <summary>
/// A small panel (%Panel) pointing at a card on the board, with what can be done with it there (e.g. a member's arts, the
/// ways a character can attack). What's in it are card detail parts (ICardDetailPart) placed under the panel by each
/// game's scene, so they activate skills and commands like the card details do. A press outside closes it.
/// </summary>
[GlobalClass]
public partial class CardBubble : Control
{
    /// <summary>The panel's width, unless what's in it needs more; its height is its content's.</summary>
    [Export] public float Width { get; set { field = value; Place(); } } = 560;
    /// <summary>The space kept between the panel and the screen's edges.</summary>
    [Export] public float ScreenMargin { get; set { field = value; Place(); } } = 20;
    /// <summary>Seconds it takes to fade in.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.01, or_greater")] public float FadeTime { get; set; } = 0.12f;

    [ExportGroup("Tip")]
    /// <summary>The tip pointing at the card: its width along the panel, and its length.</summary>
    [Export] public Vector2 TipSize { get; set { field = value; Place(); } } = new(48, 32);
    /// <summary>The space between the tip and the card.</summary>
    [Export] public float TipGap { get; set { field = value; Place(); } } = 6;
    /// <summary>How close to the panel's corners the tip may be.</summary>
    [Export] public float TipCornerMargin { get; set { field = value; Place(); } } = 24;
    /// <summary>The tip's colours, to match the panel's style.</summary>
    [Export] public Color TipColor { get; set { field = value; Place(); } } = new(0.1f, 0.11f, 0.15f);
    [Export] public Color TipBorderColor { get; set { field = value; Place(); } } = new(1f, 0.85f, 0.2f);
    [Export] public float TipBorderWidth { get; set { field = value; Place(); } } = 4;

    /// <summary>A press outside the panel, which closed it: where it was (global), and the card it was open for.</summary>
    public event Action<Vector2, CardDetail>? PressedOutside;

    PanelContainer panel = null!;
    Control tip = null!;
    CardDetail? shown;
    // The card pointed at, on the screen
    Rect2 target;
    Vector2 tipEnd;
    bool above;
    Tween? fading;

    public override void _Ready()
    {
        panel = GetNode<PanelContainer>("%Panel");
        tip = GetNode<Control>("%Tip");
        MouseFilter = MouseFilterEnum.Stop;
        // Texts wrap once the panel has its width, which changes its height
        panel.MinimumSizeChanged += () => Callable.From(Place).CallDeferred();
        tip.Draw += DrawTip;
        Hide();
    }

    /// <summary>Opens for <paramref name="detail"/>, pointing at <paramref name="card"/>, its card on the board.</summary>
    public void Show(CardDetail detail, Control card)
    {
        shown = detail;
        target = card.GetGlobalTransform() * new Rect2(Vector2.Zero, card.Size);
        foreach(var part in this.Descendants<ICardDetailPart>()) part.Show(detail);
        Show();
        Place();
        FadeIn();
    }

    private async void FadeIn()
    {
        fading?.Kill();
        Modulate = Colors.Transparent;
        var opened = shown;
        // Its texts only wrap, and say their height, once laid out. A height that ends up what it was for the card before
        // isn't announced as a change, so it's placed again here
        for(int i = 0; i < 2; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if(!IsInstanceValid(this) || !IsInsideTree() || !ReferenceEquals(opened, shown)) return;
            Place();
        }
        fading = CreateTween();
        fading.TweenProperty(this, "modulate", Colors.White, FadeTime);
    }

    // Above the card when there's room, else below it; always inside the screen
    private void Place()
    {
        if(!IsNodeReady() || !Visible || shown is null) return;
        var card = GetGlobalTransform().AffineInverse() * target;
        var size = panel.GetCombinedMinimumSize() with { X = Mathf.Max(Width, panel.GetCombinedMinimumSize().X) };
        var reach = TipSize.Y + TipGap;
        above = card.Position.Y - reach - size.Y >= ScreenMargin;
        var top = above ? card.Position.Y - reach - size.Y : card.End.Y + reach;
        var center = card.GetCenter().X;
        panel.Size = size;
        panel.Position = new(
            Within(center - size.X / 2, ScreenMargin, Size.X - ScreenMargin - size.X),
            Within(top, ScreenMargin, Size.Y - ScreenMargin - size.Y));
        var tipReach = TipCornerMargin + TipSize.X / 2;
        tipEnd = new(Within(center, panel.Position.X + tipReach, panel.Position.X + size.X - tipReach), above ? card.Position.Y - TipGap : card.End.Y + TipGap);
        tip.QueueRedraw();
    }

    // The least when there's no room for both
    private static float Within(float value, float least, float most) => Mathf.Max(least, Mathf.Min(value, most));

    // Over the panel's border, so the two read as one shape
    private void DrawTip()
    {
        var rect = panel.GetRect();
        var side = above ? rect.End.Y - TipBorderWidth : rect.Position.Y + TipBorderWidth;
        // Pushed onto the card by a panel with no room: there's nothing between them to draw
        if(above ? tipEnd.Y <= side : tipEnd.Y >= side) return;
        Vector2 left = new(tipEnd.X - TipSize.X / 2, side), right = new(tipEnd.X + TipSize.X / 2, side);
        tip.DrawColoredPolygon([ left, right, tipEnd ], TipColor);
        tip.DrawPolyline([ left, tipEnd, right ], TipBorderColor, TipBorderWidth, antialiased: true);
    }

    public override void _GuiInput(InputEvent e)
    {
        if(e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press || shown is not { } detail) return;
        AcceptEvent();
        Hide();
        PressedOutside?.Invoke(GetGlobalTransform() * press.Position, detail);
    }
}
