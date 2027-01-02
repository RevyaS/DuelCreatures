using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Premade;

/// <summary>
/// The human player of Hololive (see InputProvider for what every game does). The main phase and the performance step
/// are answered by their strategies, a moment for skills (e.g. a die about to roll) by its prompt.
/// </summary>
public partial class HololiveInputProvider : InputProvider<HololiveGameSession, HololivePlayArea, HololiveBoardView>,
    IProvide<IArtDamages>, IArtDamages
{
    /// <summary>Redrawing the starting hand: the answer that redraws (the card prompt screen's OK).</summary>
    [Godot.Export] public string RedrawText { get; set; } = "Redraw";
    /// <summary>Redrawing the starting hand: the answer that keeps the hand (the card prompt screen's Cancel).</summary>
    [Godot.Export] public string KeepText { get; set; } = "Keep";

    /// <summary>The location tags on cards offered to pick (HololiveCardTags.tres).</summary>
    [Godot.Export] public HololiveCardTags CardTags { get; set; } = null!;
    protected override CardIndicators? LocationTags => CardTags;
    protected override CardTag? TagOf(CardBase card) => Input.TagOf(card);

    // For the arts in the bubble and the card details
    IArtDamages IProvide<IArtDamages>.Value() => this;
    int IArtDamages.DamageOf(CardInPlay member, HololiveArt art) => Session.ArtDamage(member, art);

    // Made once the game is shown
    HololiveInput Input = null!;

    protected override void OnShown(ArcDriver driver, HololiveGameSession session)
    {
        Input = new(this, CardTags);
        // Every die roll, both players', shown in step with the board (the HUD's %DiceRoll)
        GetNode<DiceRollPanel>("%DiceRoll").Bind(session);
        // Each player's status bar, at their edge of the screen
        var (player, opponent) = Board.AreasOf(session);
        GetNode<HololiveStatusBar>("%PlayerStatus").Follow(player, driver);
        GetNode<HololiveStatusBar>("%OpponentStatus").Follow(opponent, driver);
    }

    protected override IEnumerable<IQuestionStrategy> QuestionStrategies() =>
    [
        new HololiveMulliganStrategy(Input),
        new HololiveCheerStrategy(Input),
        new HololiveLifeCheerStrategy(Input),
        new HololiveSkillCheerStrategy(Input),
        new HololiveNewCenterStrategy(Input),
        new FieldCardQuestionStrategy(Views.FieldSelect, Input.OnStage),
        new CardSelectQuestionStrategy(Views.CardSelect, Input.TagOf),
    ];

    // Both hands going back under the deck
    protected override DeckEnd? DeckEndOf(IQuestionPurpose purpose) => purpose is ShuffleHandsRequest ? DeckEnd.Bottom : base.DeckEndOf(purpose);

    protected override IEnumerable<IConfirmationStrategy> ConfirmationStrategies() => [ new HololiveRedrawStrategy(Input, RedrawText, KeepText) ];

    protected override async Task<Request> Act(ActionChoice offered, IActionMoment where) => where switch
    {
        HololiveMainPhase => await new HololiveMainPhaseStrategy(Input, offered).Answer(),
        HololivePerformancePhase => await new HololivePerformanceStrategy(Input, offered).Answer(),
        OpenWindow open => await new HololiveSkillWindowPrompt(Input, offered, open).Answer(),
        _ => await base.Act(offered, where),
    };
}
