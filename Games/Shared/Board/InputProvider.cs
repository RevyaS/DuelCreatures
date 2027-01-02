using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Premade;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;
using Godot;

/// <summary>
/// The human player of a game, and the screen showing it: what every game's input provider does the same way. It goes
/// through these states, in this order, each a region below:
/// <list type="number">
/// <item><b>Ready</b> (_Ready): the scene's parts are found. No game yet.</item>
/// <item><b>Following</b> (<see cref="SetEventBus"/>, before the game starts): hears the coin flip and the skills used.</item>
/// <item><b>Shown</b> (<see cref="Show"/>, once the game started): the game is on the board and <see cref="shown"/> is set.</item>
/// <item><b>Asked</b> (IPlayerInput, any number of times): ArC asks, the player answers. Every question goes through
/// <see cref="Ask"/>; who answers it is <see cref="Act"/> (the phase strategies) or the <see cref="QuestionRouter"/>
/// (the question strategies, the game's before the shared ones).</item>
/// </list>
/// Only "who goes first?" is asked before Shown: the turn order intro answers it.
/// The scene has %CardListComponent, %CardDetails (a CardDetailsOverlay), %CardFlights, %TurnOrderIntro, the input views
/// (<see cref="InputViews"/>) and the game's board view anywhere under it.
/// </summary>
public abstract partial class InputProvider<TSession, TPlayArea, TBoardView> : Control, IPlayerInput, IProvide<IActivationGate>, IProvide<ICardLister>, IProvide<PresentationContext>
    where TSession : GameSession
    where TPlayArea : PlayAreaBase
    where TBoardView : BoardView<TSession, TPlayArea>
{
    [Export] public string ChooseSkillToResolveText { get; set; } = "Select the skill to resolve first";
    [Export] public string ActivateSkillText { get; set; } = "Select Skill to Activate";
    [Export] public string YesText { get; set; } = "Yes";
    [Export] public string NoText { get; set; } = "No";
    /// <summary>The two answers to where a card goes back into the deck.</summary>
    [Export] public string TopOfDeckText { get; set; } = "Top";
    [Export] public string BottomOfDeckText { get; set; } = "Bottom";

    [ExportGroup("Pacing")]
    /// <summary>Seconds what just happened stays in view before a question about it opens its screen.</summary>
    [Export(PropertyHint.Range, "0, 2, 0.05, or_greater")] public float BeforePromptTime { get; set; } = 0.25f;
    /// <summary>Seconds the board shows again after a screen closes, before what the answer leads to plays.</summary>
    [Export(PropertyHint.Range, "0, 2, 0.05, or_greater")] public float AfterPromptTime { get; set; } = 0.15f;

    #region Ready
    public TBoardView Board { get; private set; } = null!;
    public CardList CardListComponent { get; private set; } = null!;
    public CardDetailsOverlay CardDetails { get; private set; } = null!;
    public InputViews Views { get; private set; } = null!;
    public InputBoard InputBoard { get; private set; } = null!;
    /// <summary>Card details and zone lists, on taps that answer nothing.</summary>
    protected CardInspector Inspector { get; private set; } = null!;
    /// <summary>The game's card tags, exported by its input provider: checked when the scene opens, so a missing one fails there.</summary>
    protected abstract CardIndicators? LocationTags { get; }
    /// <summary>The tag of the place holding <paramref name="card"/>, either player's; null when it has none.</summary>
    protected abstract CardTag? TagOf(CardBase card);

    // The HUD slot showing both play areas' resolution zones, when the game's HUD has one
    CardSlot? resolution;
    TurnOrder turnOrder = null!;

    // Board animations play from this queue; prompts wait until it's done
    public Presenter Presenter { get; } = new();
    /// <summary>The board's presentation from the player's side, e.g. to play a sound in step with the board as the player acts.</summary>
    public PresentationContext Presentation => Shown.Driver.ContextFor(BoardSide.Player);
    // For everything beside the board (the HUD, the panels): the same one the board gives its own components
    PresentationContext IProvide<PresentationContext>.Value() => Shown.Driver.ContextFor(BoardSide.Both);

    /// <summary>What the card details may activate: nothing, unless the current scope puts its gate in (InputScope.Activatable).</summary>
    public ActivationGateSlot Activations { get; } = new();
    IActivationGate IProvide<IActivationGate>.Value() => Activations;
    // The details' attached cards, on the card list
    ICardLister IProvide<ICardLister>.Value() => Inspector;

    public override void _Ready()
    {
        (LocationTags ?? throw new InvalidOperationException($"{GetPath()}: set its card tags (the game's CardTags resource)")).EnsureComplete();
        Board = this.Descendants<TBoardView>().FirstOrDefault()
            ?? throw new InvalidOperationException($"{GetPath()}: put the game's board scene ({typeof(TBoardView).Name}) under the input provider");
        CardListComponent = GetNode<CardList>($"%{nameof(CardListComponent)}");
        CardDetails = GetNode<CardDetailsOverlay>($"%{nameof(CardDetails)}");
        turnOrder = new(GetNode<TurnOrderIntro>("%TurnOrderIntro"));
        // The ability card being resolved, whoever played it: shown only while it's there
        resolution = GetNodeOrNull<CardSlot>("%Resolution");
        if(resolution is not null)
        {
            resolution.Visible = false;
            resolution.Presented += content => resolution.Visible = content.Count > 0;
        }
        Views = InputViews.Find(this, CardDetails.Show);
        GetNode<LookedAtPanel>("%LookedAt").CardPressed += card => CardDetails.Show(new CardDetail(card));
        InputViews.FollowSkills(this, ResolvingSkills);
        // The details stay usable while a card list is open (reading them doesn't close it)
        CardListComponent.LetThrough(CardDetails.Details);
        // Card flights draw above the board and below the HUD (see the scene)
        Presenter.Flights = GetNode<CardFlightLayer>("%CardFlights");
        // The HUD's buttons, wherever they are in the scene, and the hint
        InputBoard = new(Activations, this.Descendants<BoardButtonView>(), HintLabel(), this.Descendants<AimIndicatorLayer>().FirstOrDefault(),
            this.Descendants<SkillActivationArea>().FirstOrDefault());
        InputBoard.Gestures.Subscribe<ButtonPressed>(pressed =>
        {
            if(Board.SoundOf(pressed.Button) is { } cue) Presentation.PlaySfx(cue);
        });
        foreach(var prompt in this.Descendants<PromptButtons>()) prompt.Pressed += button =>
        {
            if(Board.SoundOf(button) is { } cue) Presentation.PlaySfx(cue);
        };
        // A skill activated from the details: they close, the skill goes on on the board
        InputBoard.Gestures.Subscribe<SkillActivated>(_ => CardDetails.Hide());
        Inspector = new(CardListComponent, CardDetails, InputBoard, IsSpent);
        if(Views.CardBubble is { } bubble) Inspector.Follow(bubble);

        // The board and the layout around it; the HUD and the prompts, beside it, set their own
        BoardMouse.LetThrough(this.GetChildren().First(child => child == Board || child.IsAncestorOf(Board)));
        if(OS.IsDebugBuild()) ReportCoveredZones();
    }

    // What shows from the start: a prompt opening later may cover the board
    private async void ReportCoveredZones()
    {
        var pressable = BoardMouse.Pressable(this);
        // Until the containers placed everything
        for(int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if(!IsInstanceValid(this) || !IsInsideTree()) return;
        foreach(var covered in BoardMouse.Covered(pressable.Where(IsInstanceValid).ToList())) GD.PushError(covered.Describe());
    }

    /// <summary>Where the hint is: the first InputHintLabel in the scene unless the game says.</summary>
    protected virtual InputHintLabel? HintLabel() => this.Descendants<InputHintLabel>().FirstOrDefault();
    #endregion

    #region Following
    /// <summary>The player's skills being used, for every view of the skill asking (the pinned details, the screens' banners).</summary>
    public ResolvingSkills ResolvingSkills { get; } = new();

    List<IDisposable> subscriptions = [];

    /// <summary>
    /// Follows the game on <paramref name="eventBus"/>, before it starts: the coin flip, and the player's own skills, each
    /// pinned while it's used (what they're asked meanwhile is for it).
    /// </summary>
    public void SetEventBus(EventBus eventBus)
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions =
        [
            turnOrder.Follow(eventBus),
            eventBus.Subscribe<SkillUseStartedEvent>(started =>
            {
                if(IsOwn(started.Run)) ResolvingSkills.Started(started.Run.Self, started.Run.Skill);
                return Task.CompletedTask;
            }),
            eventBus.Subscribe<SkillUseEndedEvent>(ended =>
            {
                if(IsOwn(ended.Run)) ResolvingSkills.Finished(ended.Run.Skill);
                return Task.CompletedTask;
            }),
            ..Subscribe(eventBus),
        ];
    }

    /// <summary>What else the game follows (e.g. a chain); disposed when the event bus changes.</summary>
    protected virtual IEnumerable<IDisposable> Subscribe(EventBus eventBus) => [];

    // Nobody's skill is the player's until the game is shown
    private bool IsOwn(SkillRun run) => shown is not null && run.PlayArea.IsSame(shown.PlayArea);
    #endregion

    #region Shown
    // Everything known once the game is shown; the human is player 1
    sealed record ShownGame(TSession Session, TPlayArea PlayArea, TPlayArea OpponentPlayArea, ArcDriver Driver);
    // Null until Show: the only state that says whether there's a game
    ShownGame? shown;
    ShownGame Shown => shown ?? throw new InvalidOperationException($"{Name} was asked about the game before it was shown ({nameof(Show)})");

    public TSession Session => Shown.Session;
    public TPlayArea PlayArea => Shown.PlayArea;
    public TPlayArea OpponentPlayArea => Shown.OpponentPlayArea;

    // Set with shown
    QuestionRouter router = null!;

    /// <summary>Shows <paramref name="session"/> on the board and the HUD, face-down cards in <paramref name="sleeves"/>. Call once its game has started.</summary>
    public void Show(TSession session, BoardSleeves sleeves)
    {
        shown?.Driver.Dispose();
        var (player, opponent) = Board.AreasOf(session);
        var driver = Board.Show(session, Presenter, sleeves, resolution);
        shown = new(session, player, opponent, driver);

        Inspector.Follow(driver);
        // Cards either player's effects look at, in step with the board
        GetNode<LookedAtPanel>("%LookedAt").Bind(session, driver, this, ShowsLook, ShowsReveal);
        Views.Attach(InputBoard, driver, FieldRoot);
        OnShown(driver, session);
        InputBoard.Attach(driver);

        router = new(
            [
                ..QuestionStrategies(),
                new ZoneQuestionStrategy(Views.FieldSelect),
                new SkillOptionQuestionStrategy(Views.SwipeUp, CardDetails.Show),
                new SkillOrderQuestionStrategy(Views.SwipeUp, ChooseSkillToResolveText, TagOf, CardDetails.Show),
                new TopOrBottomQuestionStrategy(Views.CardPrompt, TopOfDeckText, BottomOfDeckText),
                new ButtonQuestionStrategy(this),
            ],
            [
                ..ConfirmationStrategies(),
                new SkillConfirmationStrategy(Views.SwipeUp, ActivateSkillText, CardDetails.Show),
                new CardConfirmationStrategy(Views.CardPrompt, YesText, NoText),
                new YesNoConfirmationStrategy(this, YesText, NoText),
            ]);
    }

    /// <summary>Whether cards being looked at are shown on the panel for it: all, unless the game shows some its own way.</summary>
    protected virtual bool ShowsLook(CardsLookedAtEvent looked) => true;

    /// <summary>Whether a card being revealed is shown on the same panel, to both players: none, unless the game says so.</summary>
    protected virtual bool ShowsReveal(RevealRequest reveal) => false;

    /// <summary>Whether <paramref name="card"/>, listed from <paramref name="zone"/>, can't be used from there anymore, which darkens it; none unless the game says.</summary>
    protected virtual bool IsSpent(ICardSpace zone, CardBase card) => false;

    /// <summary>What the field selection screen enlarges: the board unless the game says (e.g. the board with the HUD rows under it).</summary>
    protected virtual Control FieldRoot => Board;

    /// <summary>The game is shown: the game makes what its strategies work with (its GameInput), and attaches its own screens.</summary>
    protected abstract void OnShown(ArcDriver driver, TSession session);

    /// <summary>The game's own answers to Choose, the most specific first; its last ones take any cards. Asked for after <see cref="OnShown"/>.</summary>
    protected abstract IEnumerable<IQuestionStrategy> QuestionStrategies();

    /// <summary>The game's own answers to Yes or No questions. Asked for after <see cref="OnShown"/>.</summary>
    protected virtual IEnumerable<IConfirmationStrategy> ConfirmationStrategies() => [];

    /// <summary>
    /// Who goes first, on the turn order intro. <paramref name="started"/> is the session's StartGame, done once the
    /// starting player is decided; call this once the game is shown.
    /// </summary>
    public Task ShowTurnOrder(Task started) => turnOrder.Show(Session, PlayArea, started);

    public override void _ExitTree() => shown?.Driver.Dispose();
    #endregion

    #region Asked
    /// <summary>
    /// How every question is answered: once the board has shown what happened, the player answers with the skill
    /// asking (<paramref name="by"/>, either player's) pinned, the answer is checked, and the details read meanwhile close
    /// (they'd cover what the answer starts). The game only goes on once the screen is gone and the board is back in place.
    /// <paramref name="interrupts"/>: asked in the middle of something, which is left in view a moment first.
    /// </summary>
    private async Task<T> Ask<T>(QuestionSource? by, Func<Task<T>> answer, Func<T, T> check, bool interrupts = true)
    {
        if(shown is null) throw new InvalidOperationException($"{Name} was asked something before the game was shown ({nameof(Show)})");
        if(interrupts && !Presenter.IsIdle)
        {
            await Presenter.WhenIdle();
            await this.Wait(BeforePromptTime);
        }
        await Presenter.WhenIdle();

        var opened = false;
        void OnScreen() => opened |= InputView.Current is not null;
        InputView.CurrentChanged += OnScreen;
        T answered;
        try
        {
            answered = check(await ResolvingSkills.Asking(by, answer));
        }
        finally
        {
            InputView.CurrentChanged -= OnScreen;
        }
        CardDetails.Hide();
        // Until the screen is gone and the board, which it may have enlarged, laid out again: cards fly from where they are
        for(int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if(opened) await this.Wait(AfterPromptTime);
        return answered;
    }

    public Task<Request> ChooseAction(ActionChoice choice)
        => Ask(null, () => Act(choice, choice.Where), choice.Expect, interrupts: choice.Where is OpenWindow);

    public Task<IReadOnlyList<T>> Choose<T>(Choosing<T> question) => Ask(question.AskedBy, () => router.Answer(question), question.Expect);

    // Who goes first is asked as the game starts, before it is shown
    public Task<bool> Confirm(Confirmation question) => question.Purpose is GoFirstQuestion
        ? turnOrder.AskGoFirst()
        : Ask(AskerShown(question), () => router.Confirm(question), answer => answer);

    // "Use this skill?" shows the skill's card itself
    private static QuestionSource? AskerShown(Confirmation question) => question.Purpose is ActivateSkillRequest ? null : question.AskedBy;

    /// <summary>Cards onto zones in one answer: placed on the enlarged field.</summary>
    public Task<IReadOnlyList<Placement<TCard, TSpace>>> Assign<TCard, TSpace>(Assigning<TCard, TSpace> question)
        where TCard : CardBase
        where TSpace : class, ISingleSpace, ICardDestination<TCard>
        => Ask(question.AskedBy, () => Views.FieldSelect.Assign(question), question.Expect);

    /// <summary>Cards put in order on the card arrange screen (%CardArrange); anything else, or no such screen, has no gesture.</summary>
    public Task<IReadOnlyList<T>> Order<T>(Ordering<T> question) => Ask(question.AskedBy, () => Arrange(question), question.Expect);

    private async Task<IReadOnlyList<T>> Arrange<T>(Ordering<T> question)
    {
        if(!typeof(CardBase).IsAssignableFrom(typeof(T)))
        {
            throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(T), "only cards can be put in order");
        }
        var arrange = Views.CardArrange
            ?? throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(T), "the input provider has no %CardArrange screen");
        return (await arrange.Arrange(question.Items.Cast<CardBase>().ToList(), question.Prompt, DeckEndOf(question.Purpose))).Cast<T>().ToList();
    }

    /// <summary>The end of the deck the cards put in order for <paramref name="purpose"/> go to, null when neither; a game adds its own purposes.</summary>
    protected virtual DeckEnd? DeckEndOf(IQuestionPurpose purpose) => purpose switch
    {
        TopOrderQuestion => DeckEnd.Top,
        BottomOrderQuestion => DeckEnd.Bottom,
        _ => null,
    };

    /// <summary>The game's strategy for <paramref name="where"/> (the phase or window asking) picks one of <paramref name="offered"/>.</summary>
    protected virtual Task<Request> Act(ActionChoice offered, IActionMoment where)
        => throw new NotSupportedException($"{GetType().Name} has no gesture for a choice in {where}. Offered: {offered}");
    #endregion
}
