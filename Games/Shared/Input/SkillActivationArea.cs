using System;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// A part of the board where a card dragged out of the hand is let go to use it (e.g. a Hololive support played), so
/// no zone has to stand for "use this". It takes only the cards the open input scope offers (InputScope.DropToActivate)
/// and, while one hovers over it, is tinted (<see cref="HoveredColor"/>, <see cref="BorderColor"/>) and shows
/// <see cref="Text"/>. Its place and size are the scene's; found by position (CardDrag), it never takes the mouse.
/// </summary>
[GlobalClass]
[Tool]
public partial class SkillActivationArea : Control, ICardDropTarget
{
    /// <summary>The tint while a card it takes hovers over it.</summary>
    [Export] public Color HoveredColor { get; set; } = new(1f, 0.85f, 0.2f, 0.2f);
    [Export] public Color BorderColor { get; set; } = new(1f, 0.85f, 0.2f, 0.8f);
    [Export] public float BorderWidth { get; set; } = 6;
    /// <summary>What letting go here does, shown in the middle while a card hovers.</summary>
    [Export] public string Text { get; set; } = "Use";
    [Export] public int FontSize { get; set; } = 64;

    Func<CardBase, bool>? offered;
    bool hovering;

    /// <summary>A card it takes was let go on it.</summary>
    public event Action<CardBase>? Dropped;

    public override void _Ready()
    {
        if(Engine.IsEditorHint()) return;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _ExitTree()
    {
        if(Engine.IsEditorHint()) return;
        CardDrag.Unregister(this);
    }

    /// <summary>Takes the cards <paramref name="cards"/> accepts; null takes none.</summary>
    public void Offer(Func<CardBase, bool>? cards)
    {
        offered = cards;
        if(cards is null) CardDrag.Unregister(this);
        else CardDrag.Register(this);
        SetCardHovering(false);
    }

    public Control DropRegion => this;

    public bool AcceptsCard(Card card) => offered is not null && IsVisibleInTree() && card.CurrentCard is { } dragged && offered(dragged);

    public void SetCardHovering(bool hovering)
    {
        this.hovering = hovering;
        QueueRedraw();
    }

    public void DropCard(Card card)
    {
        SetCardHovering(false);
        if(card.CurrentCard is { } dropped) Dropped?.Invoke(dropped);
    }

    public override void _Draw()
    {
        if(Engine.IsEditorHint() || !hovering) return;
        var rect = new Rect2(Vector2.Zero, Size);
        DrawRect(rect, HoveredColor);
        DrawRect(rect, BorderColor, filled: false, width: BorderWidth);
        var font = GetThemeDefaultFont();
        var size = font.GetStringSize(Text, HorizontalAlignment.Left, -1, FontSize);
        var baseline = new Vector2((Size.X - size.X) / 2, (Size.Y - size.Y) / 2 + font.GetAscent(FontSize));
        DrawString(font, baseline, Text, HorizontalAlignment.Left, -1, FontSize, BorderColor);
    }
}
