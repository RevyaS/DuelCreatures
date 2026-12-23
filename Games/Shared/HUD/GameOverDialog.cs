using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Shown when a game ends: who won, the tickets gained (saved to the profile, if one is open), and what to do next:
/// play again, pick another deck, or go back to the main menu. The game's session says how to play again and which decks
/// it offers (<see cref="Initialize"/>).
/// </summary>
public partial class GameOverDialog : PanelContainer
{
    Button PlayNextGame = null!, ChangeDeck = null!, MainMenu = null!;
    GUIManager GUIManager = null!;
    DataManager DataManager = null!;
    Label Result = null!, TicketGained = null!;
    Action playNextGame = () => {};
    Func<IEnumerable<ChoiceDialog.Choice>> deckChoices = () => [];

    [Export] public string WinText { get; set; } = "You Win!";
    [Export] public string LoseText { get; set; } = "You Lose :(";
    [Export] public string SelectDeckTitle { get; set; } = "Select Deck";

    public override void _Ready()
    {
        GUIManager = GUIManager.Get(this);
        DataManager = DataManager.Get(this);

        Result = GetNode<Label>($"%{nameof(Result)}");
        TicketGained = GetNode<Label>($"%{nameof(TicketGained)}");

        PlayNextGame = GetNode<Button>($"%{nameof(PlayNextGame)}");
        ChangeDeck = GetNode<Button>($"%{nameof(ChangeDeck)}");
        MainMenu = GetNode<Button>($"%{nameof(MainMenu)}");

        PlayNextGame.Pressed += () => playNextGame();
        ChangeDeck.Pressed += () => ChoiceDialog.Show(this, SelectDeckTitle, deckChoices());
        MainMenu.Pressed += GUIManager.OpenMainScreen;
    }

    /// <summary>How to play again (<paramref name="playNextGame"/>) and the decks to pick from instead (<paramref name="deckChoices"/>, each starting a game).</summary>
    public void Initialize(Action playNextGame, Func<IEnumerable<ChoiceDialog.Choice>> deckChoices)
    {
        this.playNextGame = playNextGame;
        this.deckChoices = deckChoices;
    }

    /// <summary>Shows the result; <paramref name="damageDealt"/> counts towards the tickets of a lost game.</summary>
    public void Set(bool playerWins, int damageDealt)
    {
        Result.Text = playerWins ? WinText : LoseText;

        if(DataManager.Profiles.Current is not null)
        {
            var reward = playerWins ? Rewards.WIN_GAME_TICKETS : Rewards.LOSE_TICKETS_PER_DAMAGE * damageDealt;
            TicketGained.Text = $"Tickets: {reward}";
            TicketGained.Show();
            DataManager.Profiles.AddTickets(reward);
        }
        else
        {
            TicketGained.Hide();
        }
    }
}
