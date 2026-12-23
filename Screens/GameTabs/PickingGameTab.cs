using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// A game's tab where the player picks a deck, then an opponent. Its scene inherits GameTab.tscn and adds a button per
/// opponent under %Opponent, named like its <typeparamref name="TOpponent"/>; the Random button is already there.
/// </summary>
public abstract partial class PickingGameTab<TDeck, TOpponent> : GameTab
    where TDeck : class, IDeckChoice
    where TOpponent : struct, Enum
{
    const string RandomButton = "Random";

    VBoxContainer Deck = null!, Opponent = null!;

    // What's picked: no deck at first; no opponent means a random one
    TDeck? deck;
    TOpponent? opponent;

    protected abstract IEnumerable<TDeck> Decks();
    protected abstract TOpponent RandomOpponent();
    protected abstract void Play(TDeck deck, TOpponent opponent);

    public override bool CanPlay => deck is not null;

    public override void Play()
        => Play(deck ?? throw new InvalidOperationException($"{Name}: no deck is picked"), opponent ?? RandomOpponent());

    public override void _Ready()
    {
        Deck = GetNode<VBoxContainer>($"%{nameof(Deck)}");
        Opponent = GetNode<VBoxContainer>($"%{nameof(Opponent)}");
        SetUpOpponents();
        ListDecks();
    }

    private void SetUpOpponents()
    {
        var group = new ButtonGroup();
        foreach(var button in Opponent.Descendants<Button>())
        {
            var choice = OpponentOf(button);
            button.ToggleMode = true;
            button.ButtonGroup = group;
            button.Pressed += () =>
            {
                opponent = choice;
                NotifyChanged();
            };
        }
    }

    private static TOpponent? OpponentOf(Button button)
    {
        string name = button.Name;
        if(name == RandomButton) return null;
        return Enum.TryParse<TOpponent>(name, out var opponent) ? opponent
            : throw new NotSupportedException($"{button.GetPath()}: name the button like a {typeof(TOpponent).Name}, or {RandomButton}");
    }

    /// <summary>Lists the decks again (e.g. another profile's), with none picked.</summary>
    protected void ListDecks()
    {
        foreach(var button in Deck.Descendants<Button>().ToList())
        {
            Deck.RemoveChild(button);
            button.QueueFree();
        }

        deck = null;
        var group = new ButtonGroup();
        foreach(var choice in Decks())
        {
            var button = new Button
            {
                Text = choice.Label,
                ToggleMode = true,
                ButtonGroup = group,
                Disabled = !choice.Playable,
                AutowrapMode = TextServer.AutowrapMode.WordSmart
            };
            button.Pressed += () =>
            {
                deck = choice;
                NotifyChanged();
            };
            Deck.AddChild(button);
        }
        NotifyChanged();
    }
}
