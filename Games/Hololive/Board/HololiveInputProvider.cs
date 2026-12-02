using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Hololive;

/// <summary>
/// The human player of Hololive (see InputProvider for what every game does). The main phase and the performance step
/// are answered by their strategies; the shared prompts answer every question HololiveChoices doesn't.
/// </summary>
public partial class HololiveInputProvider : GameInputProvider<HololiveGameSession, HololivePlayArea, HololiveBoardView, HololiveInput>
{
    protected override HololiveInput CreateInput() => new(this);
    protected override GameChoices CreateChoices(HololiveInput input) => new HololiveChoices(input);

    protected override async Task<Request> Act(Offered offered, object where) => where switch
    {
        HololiveMainPhase => await new HololiveMainPhaseStrategy(Input, offered).Answer(),
        HololivePerformancePhase => await new HololivePerformanceStrategy(Input, offered).Answer(),
        _ => await base.Act(offered, where),
    };
}
