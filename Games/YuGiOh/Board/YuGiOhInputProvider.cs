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
/// phase or window asking: the Main Phases, the Battle Phase, the chain responses, priority and summon windows. Cards to
/// pick go to YuGiOhChoices (by their zones on the field, else the card selection screen); "Apply 1 of the following"
/// shows on the card whose effect asks; the chain so far is kept for the responses.
/// </summary>
public partial class YuGiOhInputProvider : GameInputProvider<YuGiOhGameSession, YuGiOhPlayArea, YuGiOhBoardView, YuGiOhInput>, IProvide<PresentationContext>
{
    YuGiOhSwipeUpPicker SwipeUp = null!;
    // The board and the HUD rows under it: what the field selection screen enlarges (no container holds it)
    Control BoardLayout = null!;

    /// <summary>The location tags on cards offered to pick (YuGiOhCardTags.tres).</summary>
    [Export] public YuGiOhCardTags CardTags { get; set; } = null!;

    /// <summary>The Attack | Defense buttons asked over a summon's zone (PositionChoice.tscn).</summary>
    [Export] public PackedScene PositionChoiceScene { get; set; } = null!;

    YuGiOhResponsesPrompt? responses;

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
    }

    protected override YuGiOhInput CreateInput() => new(this, SwipeUp, CardTags, PositionChoiceScene);
    protected override GameChoices CreateChoices(YuGiOhInput input) => new YuGiOhChoices(input);
    protected override void OnInputCreated(YuGiOhInput input) => responses = new(input);

    protected override void OnSkillStarted(SkillRun run) => InputOrNull?.Runs.Add(run);
    protected override void OnSkillEnded(SkillRun run) => InputOrNull?.Runs.Remove(run);

    // The chain so far, for the responses
    protected override IEnumerable<IDisposable> Subscribe(EventBus eventBus) =>
    [
        eventBus.Subscribe<ChainLinkAdded>(added =>
        {
            InputOrNull?.Chain.Add(added.Link);
            return Task.CompletedTask;
        }),
        eventBus.Subscribe<ChainLinkResolved>(resolved =>
        {
            InputOrNull?.Chain.Remove(resolved.Link);
            return Task.CompletedTask;
        }),
        eventBus.Subscribe<ChainResolved>(_ =>
        {
            InputOrNull?.Chain.Clear();
            return Task.CompletedTask;
        }),
    ];

    protected override async Task<Request> Act(Offered offered, object where) => where switch
    {
        YuGiOhMainPhase => await new YuGiOhMainPhaseStrategy(Input, offered).Answer(),
        YuGiOhBattlePhase => await new YuGiOhBattlePhaseStrategy(Input, offered).Answer(),
        OpenWindow open when IsResponseWindow(open) => await responses!.Answer(offered, open),
        _ => await base.Act(offered, where),
    };

    /// <summary>
    /// Cards onto zones in one answer (e.g. Exosister Stella's Special Summon: the card and its zone): placed on the
    /// enlarged field (FieldSelectScreen), a row card dragged onto a zone, or a tap giving a zone the leftmost card.
    /// </summary>
    public async Task<IReadOnlyList<Placement<TCard, TSpace>>> Assign<TCard, TSpace>(Assigning<TCard, TSpace> question)
        where TCard : CardBase
        where TSpace : class, ISingleSpace, ICardDestination<TCard>
    {
        await Presenter.WhenIdle();
        return question.Expect(await ResolvingSkills.Asking(() => Screens.FieldSelect.Assign(question)));
    }

    private static bool IsResponseWindow(OpenWindow open)
        => ReferenceEquals(open.Window, YuGiOhWindows.Responses) || ReferenceEquals(open.Window, YuGiOhWindows.Priority) || ReferenceEquals(open.Window, YuGiOhWindows.Summon);

    // "Apply 1 of the following": the card whose effect owns the step asking, among the effects being used (anyone's)
    protected override CardBase? CardAsking(IQuestionPurpose purpose) => purpose is Step step ? InputOrNull?.CardAsking(step) : null;
}
