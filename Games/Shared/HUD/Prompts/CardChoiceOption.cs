using System;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

/// <summary>
/// One answer of a <see cref="CardChoicePanel"/>: the card as it would be once answered (in %CardSpace, a square as wide
/// as the card is tall, so an upright and a sideways card line up) over its %Label. Its width is the square's, so
/// the panel's CardScale alone sets every option's size. A tap on it is <see cref="Pressed"/>.
/// </summary>
public partial class CardChoiceOption : Control
{
    Control cardSpace = null!;
    Label label = null!;
    CardContainer? holder;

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
        holder?.QueueFree();
        label.Text = look.Label;
        var size = SizeConstants.CardDefaultSize;
        float side = Mathf.Max(size.X, size.Y) * cardScale;
        cardSpace.CustomMinimumSize = new Vector2(side, side);
        // Every option as wide as its square, whatever its label says (the label wraps), so the choices line up
        CustomMinimumSize = new Vector2(side, 0);

        // The card in a CardContainer, as on the board: it scales and turns the card (sideways for Defense Position)
        // and takes the space the turned card needs; centred in the square
        holder = new CardContainer { CardScale = cardScale, MouseFilter = MouseFilterEnum.Ignore };
        cardSpace.AddChild(holder);
        if(sleeve is not null) holder.SetSleeveInfo(sleeve);
        var cardNode = CardScenes.Create(card);
        holder.AddCard(cardNode);
        cardNode.IsFront = look.FaceUp;
        cardNode.IgnoreMouse();
        holder.ChangeOrientation(look.Sideways ? Orientation.HORIZONTAL : Orientation.VERTICAL);
        holder.Size = holder.CustomMinimumSize;
        holder.Position = (new Vector2(side, side) - holder.Size) / 2;
    }

    public override void _GuiInput(InputEvent e)
    {
        if(!ZoneInput.IsClick(e)) return;
        AcceptEvent();
        Pressed?.Invoke();
    }
}
