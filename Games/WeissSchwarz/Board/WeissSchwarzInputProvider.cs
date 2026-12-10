using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The human player of Weiss Schwarz (see InputProvider for what every game does). The attack phase has its strategy
/// (WeissSchwarzAttackPhaseStrategy); any other phase's choice throws until its strategy is written. Choose and Confirm
/// go to the shared prompts.
/// </summary>
public partial class WeissSchwarzInputProvider : GameInputProvider<WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView, WeissSchwarzInput>
{
    protected override WeissSchwarzInput CreateInput() => new(this);
    protected override GameChoices CreateChoices(WeissSchwarzInput input) => new WeissSchwarzChoices(input);

    protected override async Task<Request> Act(Offered offered, object where) => where switch
    {
        WeissSchwarzAttackPhase => await new WeissSchwarzAttackPhaseStrategy(Input, offered).Answer(),
        _ => await base.Act(offered, where),
    };
}
