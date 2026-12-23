using ArC.CardGames.Components;
using DuelCreatures.Data;

/// <summary>
/// The sleeves a board shows face-down cards in: the player's (their pick for the game, DataManager.Sleeves.ForBoard)
/// and the opponent's; SecondDeck is a game's second deck's sleeve (Hololive's cheer deck), both players'.
/// <see cref="Defaults{TCard}"/> is the game's default for both (e.g. a bot-vs-bot debug scene).
/// </summary>
public sealed record BoardSleeves(SleeveInfo Player, SleeveInfo Opponent, SleeveInfo? SecondDeck = null)
{
    public static BoardSleeves Defaults<TCard>() where TCard : CardBase
    {
        var style = CardStyles.For<TCard>();
        return new(style.DefaultSleeve!, style.DefaultSleeve!, style.SecondDeckSleeve);
    }

    /// <summary>The sleeve of the cards on <paramref name="side"/> (a zone both share, like the guardian circle, takes the player's).</summary>
    public SleeveInfo For(BoardSide side) => side == BoardSide.Opponent ? Opponent : Player;

    /// <summary>The sleeve of the cards on <paramref name="side"/> of a zone holding the second deck's cards (its own sleeve if the game has one).</summary>
    public SleeveInfo ForSecondDeck(BoardSide side) => SecondDeck ?? For(side);
}
