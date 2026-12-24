using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The human player of Weiss Schwarz (see InputProvider for what every game does): the main, climax and attack phases
/// and the counter step have their strategies; any other choice throws.
/// </summary>
public partial class WeissSchwarzInputProvider : InputProvider<WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView>
{
    /// <summary>The location tags on cards offered to pick (WeissSchwarzCardTags.tres).</summary>
    [Godot.Export] public WeissSchwarzCardTags CardTags { get; set; } = null!;

    // Made once the game is shown
    WeissSchwarzInput Input = null!;

    public override void _Ready()
    {
        base._Ready();
        if(CardTags is null) throw new System.InvalidOperationException($"{GetPath()}: set {nameof(CardTags)} (WeissSchwarzCardTags.tres)");
        CardTags.EnsureComplete();
    }

    protected override void OnShown(ArcDriver driver, WeissSchwarzGameSession session) => Input = new(this, CardTags);

    protected override IEnumerable<IQuestionStrategy> QuestionStrategies() =>
    [
        new WeissSchwarzMulliganStrategy(Input),
        new FieldCardQuestionStrategy(Views.FieldSelect, Input.OnStage),
        new CardSelectQuestionStrategy(Views.CardSelect, Input.TagOf),
    ];

    protected override async Task<Request> Act(ActionChoice offered, IActionMoment where) => where switch
    {
        WeissSchwarzMainPhase => await new WeissSchwarzMainPhaseStrategy(Input, offered).Answer(),
        WeissSchwarzClimaxPhase => await new WeissSchwarzClimaxPhaseStrategy(Input, offered).Answer(),
        WeissSchwarzAttackPhase => await new WeissSchwarzAttackPhaseStrategy(Input, offered).Answer(),
        OpenWindow { Window: var window } when window.IsSame(WeissSchwarzAttackPhase.Counter)
            => await new WeissSchwarzCounterStepPrompt(Input, offered).Answer(),
        _ => await base.Act(offered, where),
    };
}
