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
/// phase or window asking: the Main Phases, the Battle Phase, the chain responses, priority and summon windows. The chain
/// so far and the effects being used are kept for the responses and for "Apply 1 of the following".
/// </summary>
public partial class YuGiOhInputProvider : InputProvider<YuGiOhGameSession, YuGiOhPlayArea, YuGiOhBoardView>, IProvide<PresentationContext>
{
    YuGiOhSwipeUpPicker SwipeUp = null!;
    // The board and the HUD rows under it: what the field selection screen enlarges (no container holds it)
    Control BoardLayout = null!;

    /// <summary>The location tags on cards offered to pick (YuGiOhCardTags.tres).</summary>
    [Export] public YuGiOhCardTags CardTags { get; set; } = null!;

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
        SwipeUp = Screens.SwipeUp as YuGiOhSwipeUpPicker
            ?? throw new InvalidOperationException($"{GetPath()}: %{nameof(InputScreens.SwipeUp)} is a {nameof(YuGiOhSwipeUpPicker)} (YuGiOhSwipeUpPicker.tscn), to show the chain");
        if(CardTags is null) throw new InvalidOperationException($"{GetPath()}: set {nameof(CardTags)} (YuGiOhCardTags.tres)");
        CardTags.EnsureComplete();
    }

    protected override Control FieldRoot => BoardLayout;

    // For the HUD's components outside the board showing the game in step with it (e.g. the phase label, life points)
    PresentationContext? hudPresentation;
    PresentationContext IProvide<PresentationContext>.Value() => hudPresentation ??= new(Presenter, Board.Sfx, BoardSide.Both);

    protected override void OnShown(ArcDriver driver, YuGiOhGameSession session)
    {
        driver.BindAll<GameSession>(this, session);
        SwipeUp.Attach(driver, FieldRoot);
        input = new(this, SwipeUp, CardTags);
        responses = new(input);
        // A card on the card prompt shows its details
        input.CardPrompt.CardPressed += card => CardDetails.Show(new CardDetail(card));
    }

    protected override IEnumerable<IQuestionStrategy> QuestionStrategies() =>
    [
        new YuGiOhCardNameStrategy(Input),
        new YuGiOhBattlePositionStrategy(Input),
        new YuGiOhPlayUnitStrategy(Input),
        new CardByZoneQuestionStrategy(Screens.FieldSelect, Input.ZoneOnField),
        new CardScreenQuestionStrategy(Screens.CardSelect, Input.TagOf),
        // "Apply 1 of the following": on the card whose effect owns the step asking, among the effects being used (anyone's)
        new SkillOptionQuestionStrategy(SwipeUp, purpose => purpose is Step step ? Input.CardAsking(step) : null, CardDetails.Show),
    ];

    protected override IEnumerable<IConfirmationStrategy> ConfirmationStrategies() => [ new YuGiOhCardConfirmationStrategy(Input.CardPrompt) ];

    // The effects being used and the chain so far
    protected override IEnumerable<IDisposable> Subscribe(EventBus eventBus) =>
    [
        eventBus.Subscribe<SkillUseStartedEvent>(started =>
        {
            input?.Runs.Add(started.Run);
            return Task.CompletedTask;
        }),
        eventBus.Subscribe<SkillUseEndedEvent>(ended =>
        {
            input?.Runs.Remove(ended.Run);
            return Task.CompletedTask;
        }),
        eventBus.Subscribe<ChainLinkAdded>(added =>
        {
            input?.Chain.Add(added.Link);
            return Task.CompletedTask;
        }),
        eventBus.Subscribe<ChainLinkResolved>(resolved =>
        {
            input?.Chain.Remove(resolved.Link);
            return Task.CompletedTask;
        }),
        eventBus.Subscribe<ChainResolved>(_ =>
        {
            input?.Chain.Clear();
            return Task.CompletedTask;
        }),
    ];

    protected override async Task<Request> Act(Offered offered, object where) => where switch
    {
        YuGiOhMainPhase => await new YuGiOhMainPhaseStrategy(Input, offered).Answer(),
        YuGiOhBattlePhase => await new YuGiOhBattlePhaseStrategy(Input, offered).Answer(),
        OpenWindow open when IsResponseWindow(open) => await responses.Answer(offered, open),
        _ => await base.Act(offered, where),
    };

    private static bool IsResponseWindow(OpenWindow open)
        => ReferenceEquals(open.Window, YuGiOhWindows.Responses) || ReferenceEquals(open.Window, YuGiOhWindows.Priority) || ReferenceEquals(open.Window, YuGiOhWindows.Summon);
}
