using System;
using System.Linq;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// A game's tab where the player picks one of the game's decks (PlayerDecks.Choices), then an opponent. Its scene inherits
/// GameTab.tscn and adds a button per opponent under %Opponent, named like its <typeparamref name="TOpponent"/>; the Random button is already there.
/// </summary>
public abstract partial class PickingGameTab<TBuilder, TOpponent> : GameTab
    where TBuilder : DeckBuilder
    where TOpponent : struct, Enum
{
    const string RandomButton = "Random";

    VBoxContainer Deck = null!, Opponent = null!;

    // What's picked: no deck at first; no opponent means a random one
    DeckChoice<TBuilder>? deck;
    TOpponent? opponent;

    /// <summary>The player's decks and data.</summary>
    protected DataManager Data { get; private set; } = null!;

    protected abstract DeckGame<TBuilder> Game { get; }
    public override DeckGame DeckGame => Game;

    protected abstract TOpponent RandomOpponent();
    protected abstract void Play(DeckChoice<TBuilder> deck, TOpponent opponent);

    public override bool CanPlay => deck is not null;

    public override void Play()
        => Play(deck ?? throw new InvalidOperationException($"{Name}: no deck is picked"), opponent ?? RandomOpponent());

    public override void _Ready()
    {
        Data = DataManager.Get(this);
        Data.Profiles.Changed += ListDecks;
        Deck = GetNode<VBoxContainer>($"%{nameof(Deck)}");
        Opponent = GetNode<VBoxContainer>($"%{nameof(Opponent)}");
        SetUpOpponents();
        ListDecks();
    }

    public override void _ExitTree()
    {
        Data.Profiles.Changed -= ListDecks;
    }

    private void SetUpOpponents()
    {
        var group = new ButtonGroup();
        foreach(var button in Opponent.Descendants<Button>())
        {
            var choice = OpponentOf(button);
            button.ToggleMode = true;
            button.ButtonGroup = group;
            button.MouseFilter = MouseFilterEnum.Pass;   // So a drag that starts on it scrolls the list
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

    // Lists the decks again (e.g. another profile's), with none picked
    private void ListDecks()
    {
        foreach(var button in Deck.Descendants<Button>().ToList())
        {
            Deck.RemoveChild(button);
            button.QueueFree();
        }

        deck = null;
        var group = new ButtonGroup();
        foreach(var choice in Data.Decks.Choices(Game))
        {
            var button = new Button
            {
                Text = choice.Label,
                Icon = choice.Icon,
                ToggleMode = true,
                ButtonGroup = group,
                Disabled = !choice.Playable,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = MouseFilterEnum.Pass   // So a drag that starts on it scrolls the list
            };
            button.AddThemeConstantOverride("icon_max_width", DeckIconWidth);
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
