/// <summary>What a finished game gives.</summary>
public static class Rewards
{
    public const int WIN_GAME_TICKETS = 250;
    public const int LOSE_TICKETS_PER_DAMAGE = 30;

    /// <summary>The tickets of a game: a fixed number when won, more for each damage dealt when lost.</summary>
    public static int TicketsFor(bool playerWins, int damageDealt) => playerWins ? WIN_GAME_TICKETS : LOSE_TICKETS_PER_DAMAGE * damageDealt;
}
