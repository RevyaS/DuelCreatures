using ArC.CardGames.WeissSchwarz;

/// <summary>Everything Weiss Schwarz's strategies and prompts work with: what every game has (GameInput).</summary>
public sealed class WeissSchwarzInput(WeissSchwarzInputProvider player)
    : GameInput<WeissSchwarzInputProvider, WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView>(player);
