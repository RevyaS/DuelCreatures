using System;
using System.Linq;
using Godot;

/// <summary>The deck builder on a game's trial deck, without a profile (so nothing can be saved, and every card counts as owned).</summary>
public partial class DeckBuilderDebug : Control
{
    public enum DebugGame { Vanguard, YuGiOh, Hololive, WeissSchwarz, OnePiece }

    [Export] public DebugGame Game { get; set; }
    /// <summary>Starts from an empty deck instead of the trial deck.</summary>
    [Export] public bool Empty { get; set; }

    public override void _Ready()
    {
        var decks = DataManager.Get(this).Decks;
        DeckGame game = Game switch
        {
            DebugGame.Vanguard => decks.Vanguard,
            DebugGame.YuGiOh => decks.YuGiOh,
            DebugGame.Hololive => decks.Hololive,
            DebugGame.WeissSchwarz => decks.WeissSchwarz,
            DebugGame.OnePiece => decks.OnePiece,
            _ => throw new NotSupportedException($"{Game} has no deck builder"),
        };
        var (name, trial) = PlayerProfiles.InitialDecks[0];
        var deck = game is VanguardDecks && !Empty ? DeckInfo.From(name, trial) : game.NewDecks().ElementAt(Empty || game is VanguardDecks ? 0 : 1).Create();

        var screen = GD.Load<PackedScene>("res://Screens/DeckBuilder/DeckBuilderScreen.tscn").Instantiate<DeckBuilderScreen>();
        screen.Initialize(game, deck, null);
        AddChild(screen);
    }
}
