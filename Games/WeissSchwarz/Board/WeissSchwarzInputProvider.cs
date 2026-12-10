using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The human player of Weiss Schwarz (see InputProvider for what every game does): the main, climax and attack phases
/// and the counter step have their strategies; any other choice throws. Choose, Confirm and Order
/// go to the shared prompts; card picks to WeissSchwarzCardSelection.
/// </summary>
public partial class WeissSchwarzInputProvider : GameInputProvider<WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView, WeissSchwarzInput>
{
    /// <summary>The location tags on cards offered to pick (WeissSchwarzCardTags.tres).</summary>
    [Godot.Export] public WeissSchwarzCardTags CardTags { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();
        if(CardTags is null) throw new System.InvalidOperationException($"{GetPath()}: set {nameof(CardTags)} (WeissSchwarzCardTags.tres)");
        CardTags.EnsureComplete();
    }

    protected override WeissSchwarzInput CreateInput() => new(this, CardTags);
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
