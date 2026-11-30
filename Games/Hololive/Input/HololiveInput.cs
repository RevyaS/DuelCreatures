using ArC.CardGames.Hololive;

/// <summary>Everything Hololive's strategies and prompts work with: what every game has (GameInput); Hololive's own screens go here.</summary>
public sealed class HololiveInput(HololiveInputProvider player)
    : GameInput<HololiveInputProvider, HololiveGameSession, HololivePlayArea, HololiveBoardView>(player)
{
}
