using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The human player of Weiss Schwarz (see InputProvider for what every game does). No phase has a strategy yet: every
/// question goes to the shared prompts, and a phase's question throws UnansweredQuestion until its strategy is written.
/// </summary>
public partial class WeissSchwarzInputProvider : GameInputProvider<WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView, WeissSchwarzInput>
{
    protected override WeissSchwarzInput CreateInput() => new(this);
    protected override GameChoices CreateChoices(WeissSchwarzInput input) => new WeissSchwarzChoices(input);
}
