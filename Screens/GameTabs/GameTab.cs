using System;
using Godot;

/// <summary>One game's tab in the main screen: what the player picks to play it. The tab's title is the node's name.</summary>
public abstract partial class GameTab : PanelContainer
{
    /// <summary>What was picked changed.</summary>
    public event Action? Changed;

    /// <summary>Everything needed to start is picked.</summary>
    public abstract bool CanPlay { get; }

    /// <summary>Starts the game with what was picked.</summary>
    public abstract void Play();

    protected void NotifyChanged() => Changed?.Invoke();
}
