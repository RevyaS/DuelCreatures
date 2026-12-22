using System;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// A card on the board (<paramref name="node"/>, showing <paramref name="target"/>) taking a dragged card onto itself,
/// until disposed: tinted while one it takes hovers, dropping it completes <see cref="Dropped"/>.
/// </summary>
public sealed class CardOnCardDrop(Card node, CardBase target, Func<CardBase, bool> takes, Color hoverTint) : ICardDropTarget, IDisposable
{
    readonly Color normal = node.Modulate;
    readonly TaskCompletionSource<IGesture> dropped = new();

    public Task<IGesture> Dropped => dropped.Task;
    public Control DropRegion => node;
    public bool AcceptsCard(Card card) => card.CurrentCard is { } dragged && takes(dragged);

    public void DropCard(Card card)
    {
        SetCardHovering(false);
        dropped.TrySetResult(new DroppedOnCard(card.CurrentCard!, target));
    }

    public void SetCardHovering(bool hovering)
    {
        if(GodotObject.IsInstanceValid(node)) node.Modulate = hovering ? hoverTint : normal;
    }

    public void Register() => CardDrag.Register(this);

    public void Dispose()
    {
        CardDrag.Unregister(this);
        SetCardHovering(false);
    }
}
