using ArC.CardGames.WeissSchwarz;

/// <summary>Everything Weiss Schwarz's strategies and prompts work with: what every game has (GameInput) and its card tags.</summary>
public sealed class WeissSchwarzInput(WeissSchwarzInputProvider player, WeissSchwarzCardTags cardTags)
    : GameInput<WeissSchwarzInputProvider, WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView>(player)
{
    /// <summary>The location tags on cards offered to pick (WeissSchwarzCardTags.tres).</summary>
    public WeissSchwarzCardTags CardTags { get; } = cardTags;
}
