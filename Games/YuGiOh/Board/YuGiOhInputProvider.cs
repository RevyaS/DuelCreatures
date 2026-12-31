using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// The human player of YuGiOh (see InputProvider for what every game does). ChooseAction goes to the strategy of the
/// phase or window asking: the Main Phases, the Battle Phase (and a battle whose target left), the chain responses, priority and summon windows. The chain
/// so far is kept for the responses. The card details read the game from it (what a card is equipped to).
/// </summary>
public partial class YuGiOhInputProvider : InputProvider<YuGiOhGameSession, YuGiOhPlayArea, YuGiOhBoardView>, IProvide<YuGiOhGameSession?>
{
    YuGiOhSwipeUpPicker SwipeUp = null!;
    // The board and the HUD rows under it: what the field selection screen enlarges (no container holds it)
    Control BoardLayout = null!;

    /// <summary>The location tags on cards offered to pick (YuGiOhCardTags.tres).</summary>
    [Export] public YuGiOhCardTags CardTags { get; set; } = null!;
    protected override CardIndicators? LocationTags => CardTags;
    protected override CardTag? TagOf(CardBase card) => Input.TagOf(card);

    // Made once the game is shown; the events before that aren't followed
    YuGiOhInput? input;
    YuGiOhInput Input => input ?? throw new InvalidOperationException($"{Name} has no game shown yet ({nameof(Show)})");
    YuGiOhResponsesPrompt responses = null!;

    public YuGiOhInputProvider()
    {
        ChooseSkillToResolveText = "Select the effect to resolve first";
        ActivateSkillText = "Activate this effect?";
    }

    public override void _Ready()
    {
        base._Ready();
        BoardLayout = GetNode<Control>($"%{nameof(BoardLayout)}");
        SwipeUp = Views.SwipeUp as YuGiOhSwipeUpPicker
            ?? throw new InvalidOperationException($"{GetPath()}: %{nameof(InputViews.SwipeUp)} is a {nameof(YuGiOhSwipeUpPicker)} (YuGiOhSwipeUpPicker.tscn), to show the chain");
    }

    protected override Control FieldRoot => BoardLayout;

    // For the card details; null until the game is shown
    YuGiOhGameSession? IProvide<YuGiOhGameSession?>.Value() => input?.Session;

    protected override void OnShown(ArcDriver driver, YuGiOhGameSession session)
    {
        driver.BindAll<GameSession>(this, session);
        SwipeUp.Attach(driver, FieldRoot);
        // Each player's status bar, at their edge of the screen
        var (player, opponent) = Board.AreasOf(session);
        GetNode<YuGiOhStatusBar>("%PlayerStatus").Follow(player, driver);
        GetNode<YuGiOhStatusBar>("%OpponentStatus").Follow(opponent, driver);
        GetNode<ChainBadgeLayer>("%ChainBadges").Follow(() => Board.ShownChain, driver);
        input = new(this, SwipeUp, CardTags);
        responses = new(input);
    }

    protected override IEnumerable<IQuestionStrategy> QuestionStrategies() =>
    [
        new YuGiOhCardNameStrategy(Input),
        new YuGiOhBattlePositionStrategy(Input),
        new YuGiOhPlayUnitStrategy(Input),
        new CardByZoneQuestionStrategy(Views.FieldSelect, Input.ZoneOnField),
        new CardSelectQuestionStrategy(Views.CardSelect, Input.TagOf),
    ];

    // The chain so far
    protected override IEnumerable<IDisposable> Subscribe(EventBus eventBus) =>
    [
        eventBus.Subscribe<ChainLinkAddedEvent>(added =>
        {
            input?.Chain.Add(added.Link);
            return Task.CompletedTask;
        }),
        eventBus.Subscribe<ChainLinkResolvedEvent>(resolved =>
        {
            input?.Chain.Remove(resolved.Link);
            return Task.CompletedTask;
        }),
        eventBus.Subscribe<ChainResolvedEvent>(_ =>
        {
            input?.Chain.Clear();
            return Task.CompletedTask;
        }),
    ];

    protected override async Task<Request> Act(ActionChoice offered, IActionMoment where) => where switch
    {
        YuGiOhMainPhase => await new YuGiOhMainPhaseStrategy(Input, offered).Answer(),
        YuGiOhBattlePhase => await new YuGiOhBattlePhaseStrategy(Input, offered).Answer(),
        YuGiOhBattle battle => await new YuGiOhBattlePhaseStrategy(Input, offered).AnswerNewTarget(battle),
        OpenWindow open when IsResponseWindow(open) => await responses.Answer(offered, open),
        _ => await base.Act(offered, where),
    };

    private static bool IsResponseWindow(OpenWindow open)
        => open.Window.IsSame(YuGiOhWindows.Responses) || open.Window.IsSame(YuGiOhWindows.Priority) || open.Window.IsSame(YuGiOhWindows.Summon);
}
