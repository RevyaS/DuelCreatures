using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Premade;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The human player of Weiss Schwarz (see InputProvider for what every game does): the main, climax and attack phases
/// and the counter step have their strategies; any other choice throws.
/// </summary>
public partial class WeissSchwarzInputProvider : InputProvider<WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView>
{
    /// <summary>The mulligan's prompt.</summary>
    [Godot.Export] public string MulliganText { get; set; } = "Tap the cards to put back and redraw, then OK";

    /// <summary>The location tags on cards offered to pick (WeissSchwarzCardTags.tres).</summary>
    [Godot.Export] public WeissSchwarzCardTags CardTags { get; set; } = null!;
    protected override CardIndicators? LocationTags => CardTags;
    protected override CardTag? TagOf(CardBase card) => Input.TagOf(card);

    // Made once the game is shown
    WeissSchwarzInput Input = null!;

    protected override void OnShown(ArcDriver driver, WeissSchwarzGameSession session)
    {
        Input = new(this, CardTags);
        // Each player's status bar, at their edge of the screen
        var (player, opponent) = Board.AreasOf(session);
        GetNode<WeissSchwarzStatusBar>("%PlayerStatus").Follow(player);
        GetNode<WeissSchwarzStatusBar>("%OpponentStatus").Follow(opponent);
    }

    protected override bool ShowsReveal(RevealRequest reveal) => true;

    protected override IEnumerable<IQuestionStrategy> QuestionStrategies() =>
    [
        new MulliganStrategy(Views.CardSelect, Input.TagOf, MulliganText, () => Input.GoesFirst),
        new WeissSchwarzTopOfDeckStrategy(Views.CardPrompt),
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
