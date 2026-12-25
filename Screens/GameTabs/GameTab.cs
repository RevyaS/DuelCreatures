using System;
using Godot;

/// <summary>One game's tab in the main screen: what the player picks to play it. The tab's title is the node's name.</summary>
public abstract partial class GameTab : PanelContainer
{
    /// <summary>The widest a deck's icon gets.</summary>
    [Export] public int DeckIconWidth { get; set; } = 90;

    public event Action? Changed;

    /// <summary>Everything needed to start is picked.</summary>
    public abstract bool CanPlay { get; }

    public abstract void Play();

    /// <summary>How the tab's game builds decks, for the deck builder.</summary>
    public abstract DeckGame DeckGame { get; }

    protected void NotifyChanged() => Changed?.Invoke();
}
