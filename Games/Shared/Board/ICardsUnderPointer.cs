using ArC.CardGames.Components;
using Godot;

/// <summary>A zone view of several cards that tells which one is at a point (e.g. to drop a card onto one member of a back stage).</summary>
public interface ICardsUnderPointer
{
    /// <summary>Its card at <paramref name="globalPoint"/>, or null when none is there.</summary>
    CardBase? CardAt(Vector2 globalPoint);

    /// <summary>Where <paramref name="card"/> is shown, in global coordinates (its slot, upright or sideways), or null.</summary>
    Rect2? CardRect(CardBase card);
}
