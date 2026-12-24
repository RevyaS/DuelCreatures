using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// A copy of a card shown above the board instead of the card itself (in flight, rising, lunging). While it's up, the nodes it
/// stands for are hidden; disposing it takes the copy away and shows them again. Use it with <c>using</c>, so an animation
/// that fails never leaves a card invisible.
/// </summary>
public sealed class StandIn : IDisposable
{
    readonly IReadOnlyList<Card?> hidden;

    /// <summary>The copy to animate.</summary>
    public Card Copy { get; }

    /// <summary>Shows <paramref name="card"/>'s copy on <paramref name="flights"/> at <paramref name="at"/> (global), hiding <paramref name="hides"/> (those there are).</summary>
    public StandIn(CardFlightLayer flights, CardBase card, Transform2D at, bool faceUp, SleeveInfo? sleeve, params IReadOnlyList<Card?> hides)
    {
        // The copy first: if it can't be made, nothing is hidden
        Copy = flights.CreateCopy(card, at, faceUp, sleeve);
        // Looks like the card it stands for, whose stats may be on its slot
        if(hides.OfType<Card>().FirstOrDefault() is { } shown) Copy.ShowsStats = shown.ShowsStats;
        hidden = hides;
        SetHidden(true);
    }

    public void Dispose()
    {
        if(GodotObject.IsInstanceValid(Copy)) Copy.QueueFree();
        SetHidden(false);
    }

    private void SetHidden(bool hide)
    {
        foreach(var node in hidden)
        {
            if(node is not null && GodotObject.IsInstanceValid(node)) node.Modulate = hide ? Colors.Transparent : Colors.White;
        }
    }
}
