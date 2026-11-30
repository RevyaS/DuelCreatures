using ArC.CardGames.Hololive;

/// <summary>
/// The human player of Hololive (see InputProvider for what every game does). The shared prompts answer every question
/// HololiveChoices doesn't; override Act for the phase strategies.
/// </summary>
public partial class HololiveInputProvider : GameInputProvider<HololiveGameSession, HololivePlayArea, HololiveBoardView, HololiveInput>
{
    protected override HololiveInput CreateInput() => new(this);
    protected override GameChoices CreateChoices(HololiveInput input) => new HololiveChoices(input);
}
