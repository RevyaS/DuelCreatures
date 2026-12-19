using System;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// One answer of a <see cref="CardChoicePanel"/>: the card as it would be once answered (in %CardSpace, a square as wide
/// as the card is tall, so an upright and a sideways card line up) over its %Label. A tap on it is <see cref="Pressed"/>.
/// </summary>
public partial class CardChoiceOption : Control
{
    Control cardSpace = null!;
    Label label = null!;
    Card? cardNode;

    /// <summary>A tap on the option: it's the answer.</summary>
    public event Action? Pressed;

    public override void _Ready()
    {
        cardSpace = GetNode<Control>("%CardSpace");
        label = GetNode<Label>("%Label");
    }

    /// <summary>Shows <paramref name="card"/> at <paramref name="cardScale"/> of the card component's size, as <paramref name="look"/> says.</summary>
    public void Show<T>(CardBase card, CardChoice<T> look, float cardScale, SleeveInfo? sleeve)
    {
        cardNode?.QueueFree();
        label.Text = look.Label;
        var size = SizeConstants.CardDefaultSize;
        float side = Mathf.Max(size.X, size.Y) * cardScale;
        cardSpace.CustomMinimumSize = new Vector2(side, side);

        cardNode = CardScenes.Create(card);
        if(sleeve is not null) cardNode.SleeveInfo = sleeve;
        cardNode.IsFront = look.FaceUp;
        cardSpace.AddChild(cardNode);
        cardNode.IgnoreMouse();
        // Centred in the square, turned and scaled around its own centre
        cardNode.Size = size;
        cardNode.PivotOffset = size / 2;
        cardNode.Position = new Vector2(side, side) / 2 - size / 2;
        cardNode.Scale = new Vector2(cardScale, cardScale);
        cardNode.RotationDegrees = look.Sideways ? 90 : 0;
    }

    public override void _GuiInput(InputEvent e)
    {
        if(!ZoneInput.IsClick(e)) return;
        AcceptEvent();
        Pressed?.Invoke();
    }
}
