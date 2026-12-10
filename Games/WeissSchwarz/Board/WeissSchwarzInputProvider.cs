using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The human player of Weiss Schwarz (see InputProvider for what every game does): the main, climax and attack phases
/// and the counter step have their strategies; any other choice throws. Choose, Confirm and Order
/// go to the shared prompts.
/// </summary>
public partial class WeissSchwarzInputProvider : GameInputProvider<WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView, WeissSchwarzInput>
{
    protected override WeissSchwarzInput CreateInput() => new(this);
    protected override GameChoices CreateChoices(WeissSchwarzInput input) => new WeissSchwarzChoices(input);

    protected override async Task<Request> Act(Offered offered, object where) => where switch
    {
        WeissSchwarzMainPhase => await new WeissSchwarzMainPhaseStrategy(Input, offered).Answer(),
        WeissSchwarzClimaxPhase => await new WeissSchwarzClimaxPhaseStrategy(Input, offered).Answer(),
        WeissSchwarzAttackPhase => await new WeissSchwarzAttackPhaseStrategy(Input, offered).Answer(),
        OpenWindow { Window: var window } when ReferenceEquals(window, WeissSchwarzAttackPhase.Counter)
            => await new WeissSchwarzCounterStepPrompt(Input, offered).Answer(),
        _ => await base.Act(offered, where),
    };
}
