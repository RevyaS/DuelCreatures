using System;
using ArC.CardGames;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;

/// <summary>Which side of the screen a player is on, for what only knows the game (a HUD label). On a board, ArcDriver.SideOf tells it of a play area.</summary>
public static class SessionSides
{
    /// <summary>The Player side for player 1, who plays on this screen (the profiles are in seat order); the Opponent side for the other.</summary>
    public static BoardSide SideOf(this GameSession session, PlayerProfile player)
    {
        var profiles = session.Game.Profiles;
        if(player.IsSame(profiles[0])) return BoardSide.Player;
        if(player.IsSame(profiles[1])) return BoardSide.Opponent;
        throw new ArgumentException("The player isn't in this game", nameof(player));
    }
}
