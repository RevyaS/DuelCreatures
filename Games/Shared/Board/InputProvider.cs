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
using Godot;

/// <summary>
/// The human player of a game, and the screen showing it: what every game's input provider does the same way. ArC asks
/// four questions; each waits for the board to finish showing what happened, is answered while the player's own skill
/// is pinned (ResolvingSkills), is checked against what was offered (Expect), and closes the card details.
/// <list type="bullet">
/// <item>ChooseAction goes to <see cref="Act"/>: the game's strategy for the phase or window asking. None by default.</item>
/// <item>Choose and Confirm go to <see cref="Answer{T}"/> and <see cref="AnswerConfirm"/>: the shared prompts by the
/// question's shape (zones on the field selection screen, cards on <see cref="ChooseCards"/>, options and skills on the
/// swipe-up picker, Yes or No). A game overrides them for its own questions and falls back to these.</item>
/// </list>
/// The scene has %CardListComponent, %CardDetails (a CardDetailsOverlay), %CardFlights, the input screens
/// (<see cref="InputScreens"/>) and the game's board view anywhere under it. Tapping a card shows its details (unless the
/// tap answers what is asked); tapping a listing zone lists it.
/// </summary>
public abstract partial class InputProvider<TSession, TPlayArea, TBoardView> : Control, IPlayerInput, IProvide<IActivationGate>
    where TSession : GameSession
    where TPlayArea : PlayAreaBase
    where TBoardView : BoardView<TSession, TPlayArea>
{
    public TBoardView Board { get; private set; } = null!;
    public CardList CardListComponent { get; private set; } = null!;
    public CardDetailsOverlay CardDetails { get; private set; } = null!;
    /// <summary>The HUD slot showing both play areas' resolution zones (%Resolution), when the game's HUD has one.</summary>
    protected CardSlot? Resolution { get; private set; }
    public InputScreens Screens { get; private set; } = null!;
    public InputBoard InputBoard { get; private set; } = null!;
    protected ArcDriver? Driver { get; private set; }

    /// <summary>The player's skills being used, for every view of the skill asking (the pinned details, the screens' banners).</summary>
    public ResolvingSkills ResolvingSkills { get; } = new();

    /// <summary>What the card details may activate: nothing, unless the current scope puts its gate in (InputScope.Activatable).</summary>
    public ActivationGateSlot Activations { get; } = new();
    IActivationGate IProvide<IActivationGate>.Value() => Activations;

    public TPlayArea PlayArea { get; private set; } = null!;
    public TPlayArea OpponentPlayArea { get; private set; } = null!;

    TSession? session;
    /// <summary>The session shown (<see cref="Show"/>).</summary>
    public TSession Session => session ?? throw new InvalidOperationException($"{Name} was asked about the game before it was shown");

    // Board animations play from this queue; prompts wait until it's done
    public Presenter Presenter { get; } = new();

    PresentationContext? presentation;
    /// <summary>The board's presentation from the player's side, e.g. to play a sound in step with the board as the player acts.</summary>
    public PresentationContext Presentation => presentation ??= new(Presenter, Board.Sfx, BoardSide.Player);

    // The zone whose cards CardListComponent is showing
    ICardSpace? listedZone;
    bool activated;
    List<IDisposable> subscriptions = [];
    // Who won the coin flip deciding who goes first, published as the game starts
    TaskCompletionSource<PlayerProfile> coinFlipWinner = new();
    TurnOrderIntro turnOrderIntro = null!;

    public override void _Ready()
    {
        Board = this.Descendants<TBoardView>().FirstOrDefault()
            ?? throw new InvalidOperationException($"{GetPath()}: put the game's board scene ({typeof(TBoardView).Name}) under the input provider");
        CardListComponent = GetNode<CardList>($"%{nameof(CardListComponent)}");
        CardListComponent.CardPressed += OnListedCardPressed;
        CardDetails = GetNode<CardDetailsOverlay>($"%{nameof(CardDetails)}");
        turnOrderIntro = GetNode<TurnOrderIntro>("%TurnOrderIntro");
        // The ability card being resolved, whoever played it: shown only while it's there
        Resolution = GetNodeOrNull<CardSlot>($"%{nameof(Resolution)}");
        if(Resolution is not null)
        {
            Resolution.Visible = false;
            Resolution.Presented += content => Resolution.Visible = content.Count > 0;
        }
        Screens = InputScreens.Find(this, CardDetails.Show);
        InputScreens.FollowSkills(this, ResolvingSkills);
        // The details stay usable while a card list is open (reading them doesn't close it)
        CardListComponent.LetThrough(CardDetails.Details);
        // Card flights draw above the board and below the HUD (see the scene)
        Presenter.Flights = GetNode<CardFlightLayer>("%CardFlights");
        // The HUD's buttons, wherever they are in the scene, and the hint
        InputBoard = new(Activations, this.Descendants<BoardButtonView>(), HintLabel(), this.Descendants<AimIndicatorLayer>().FirstOrDefault(),
            this.Descendants<SkillActivationArea>().FirstOrDefault());
        // A skill activated from the details: they close, the skill goes on on the board
        InputBoard.Gestures.Subscribe<SkillActivated>(_ => CardDetails.Hide());
    }

    /// <summary>Where the hint is: the first InputHintLabel in the scene unless the game says.</summary>
    protected virtual InputHintLabel? HintLabel() => this.Descendants<InputHintLabel>().FirstOrDefault();

    /// <summary>What the field selection screen enlarges: the board unless the game says (e.g. the board with the HUD rows under it).</summary>
    protected virtual Control FieldRoot => Board;

    /// <summary>Shows <paramref name="session"/> on the board and the HUD, face-down cards in <paramref name="sleeves"/>. Call once its game has started.</summary>
    public void Show(TSession session, BoardSleeves sleeves)
    {
        Driver?.Dispose();
        this.session = session;
        // The human is player 1
        var (player, opponent) = Board.AreasOf(session);
        Activate(player, opponent);
        var driver = Board.Show(session, Presenter, sleeves, Resolution);
        Driver = driver;
        driver.ZoneInspected += OnZoneInspected;
        driver.CardInspected += OnCardInspected;
        Screens.Attach(InputBoard, driver, FieldRoot);
        OnShown(driver, session);
        InputBoard.Attach(driver);
    }

    /// <summary>
    /// Who goes first, on the turn order intro (%TurnOrderIntro): the coin flip, the winner's choice (the player's, or
    /// waiting for the opponent's), then "Going First"/"Going Second". <paramref name="started"/> is the session's
    /// StartGame, done once the starting player is decided; call this once the game is shown (<see cref="Show"/>).
    /// </summary>
    public async Task ShowTurnOrder(Task started)
    {
        // A game that fails before its coin flip fails here
        await Task.WhenAny(coinFlipWinner.Task, started);
        if(!coinFlipWinner.Task.IsCompleted)
        {
            await started;
            throw new InvalidOperationException($"{Name}: the game started without a coin flip (TurnOrderCoinFlipped); was SetEventBus called before StartGame?");
        }
        var playerWon = IsPlayers(coinFlipWinner.Task.Result);
        await turnOrderIntro.Play(playerWon, started, () => IsPlayers(Session.StartingPlayer));
        await started;
    }

    private bool IsPlayers(PlayerProfile player) => ReferenceEquals(Session.PlayAreaOf(player), PlayArea);

    /// <summary>What only this game does once the game is shown (other screens to attach, its gestures on the driver).</summary>
    protected virtual void OnShown(ArcDriver driver, TSession session) {}

    /// <summary>Makes this the player of <paramref name="playArea"/> (the session builder calls it once the game started).</summary>
    public void Activate(TPlayArea playArea, TPlayArea opponentPlayArea)
    {
        PlayArea = playArea;
        OpponentPlayArea = opponentPlayArea;
        activated = true;
        OnActivated();
    }

    /// <summary>The game's input context and prompts, made once the play areas are known.</summary>
    protected virtual void OnActivated() {}

    /// <summary>Follows the game's skills: the player's own skill is pinned while it's used (what they're asked meanwhile is for it).</summary>
    public void SetEventBus(EventBus eventBus)
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        coinFlipWinner = new();
        subscriptions =
        [
            eventBus.Subscribe<TurnOrderCoinFlipped>(flipped => coinFlipWinner.TrySetResult(flipped.Winner)),
            eventBus.Subscribe<SkillUseStartedEvent>(started =>
            {
                OnSkillStarted(started.Run);
                if(IsOwn(started.Run)) ResolvingSkills.Started(started.Run.Self, started.Run.Skill);
                return Task.CompletedTask;
            }),
            eventBus.Subscribe<SkillUseEndedEvent>(ended =>
            {
                OnSkillEnded(ended.Run);
                if(IsOwn(ended.Run)) ResolvingSkills.Finished(ended.Run.Skill);
                return Task.CompletedTask;
            }),
            ..Subscribe(eventBus),
        ];
    }

    /// <summary>A skill (anyone's) started being used.</summary>
    protected virtual void OnSkillStarted(SkillRun run) {}
    /// <summary>A skill (anyone's) is done.</summary>
    protected virtual void OnSkillEnded(SkillRun run) {}
    /// <summary>The game's own subscriptions (sounds, a chain); disposed when the event bus changes.</summary>
    protected virtual IEnumerable<IDisposable> Subscribe(EventBus eventBus) => [];

    protected bool IsOwn(SkillRun run) => PlayArea is not null && ReferenceEquals(run.PlayArea, PlayArea);

    #region Questions
    public async Task<Request> ChooseAction(ActionChoice choice)
    {
        EnsureActivated();
        await Presenter.WhenIdle();
        var offered = new Offered(choice);
        var chosen = await ResolvingSkills.Asking(() => Act(offered, choice.Where));
        return Answered(Completes(choice, chosen) ? chosen : choice.Expect(chosen));
    }

    // A play offered with its zone left open, given the zone the card was dropped on: it stands for the offered one
    // (ArC's menu checks it by its rules, as it does any request of a type the menu allows)
    private static bool Completes(ActionChoice choice, Request chosen)
        => chosen is PlayUnitRequest { To: not null } play
        && choice.Available.OfType<PlayUnitRequest>().Any(open => open.To is null && open == play with { To = null });

    /// <summary>The game's strategy for <paramref name="where"/> (the phase or window asking) picks one of <paramref name="offered"/>.</summary>
    protected virtual Task<Request> Act(Offered offered, object where)
        => throw new NotSupportedException($"{GetType().Name} has no gesture for a choice in {where}. Offered: {offered.Describe()}");

    public async Task<IReadOnlyList<T>> Choose<T>(Choosing<T> question)
    {
        EnsureActivated();
        await Presenter.WhenIdle();
        return Answered(question.Expect(await ResolvingSkills.Asking(() => Answer(question))));
    }

    public async Task<bool> Confirm(Confirmation question)
    {
        // Asked as the game starts, before it is shown: answered on the turn order intro once its coin has landed
        if(question.Purpose is GoFirstQuestion) return await turnOrderIntro.AskGoFirst();
        EnsureActivated();
        await Presenter.WhenIdle();
        return Answered(await ResolvingSkills.Asking(() => AnswerConfirm(question)));
    }

    /// <summary>Cards put in order on the card arrange screen (%CardArrange); anything else, or no such screen, has no gesture.</summary>
    public virtual async Task<IReadOnlyList<T>> Order<T>(Ordering<T> question)
    {
        EnsureActivated();
        await Presenter.WhenIdle();
        if(!typeof(CardBase).IsAssignableFrom(typeof(T)))
        {
            throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(T), "only cards can be put in order");
        }
        var arrange = Screens.CardArrange
            ?? throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(T), "the input provider has no %CardArrange screen");
        var cards = question.Items.Cast<CardBase>().ToList();
        var ordered = await ResolvingSkills.Asking(() => arrange.Arrange(cards, question.Prompt));
        return Answered(question.Expect(ordered.Cast<T>().ToList()));
    }

    /// <summary>
    /// The shared answer by the question's shape: zones on the field selection screen, cards (and cards in play, by their
    /// cards) by <see cref="ChooseCards"/>, "choose one of" options and skills to resolve first on the swipe-up picker,
    /// one of anything else (e.g. the top or the bottom of the deck) as a button each. A game overrides it for its own
    /// questions and calls this for the rest.
    /// </summary>
    protected virtual async Task<IReadOnlyList<T>> Answer<T>(Choosing<T> question)
    {
        if(typeof(ICardSpace).IsAssignableFrom(typeof(T)))
        {
            var zones = await Screens.FieldSelect.ChooseZones(question.Offered.Cast<ICardSpace>().ToList(), question.Minimum, question.Maximum, question.Prompt, question.CanCancel);
            return zones.Cast<T>().ToList();
        }
        // Any card type, asked as CardBase, the purpose and quantity kept
        if(typeof(CardBase).IsAssignableFrom(typeof(T)))
        {
            var cards = new Choosing<CardBase>(question.Offered.Cast<CardBase>().ToList(), question.Quantity, question.Prompt, question.Purpose, question.CanCancel);
            return cards.Offered.Count == 0 ? [] : (await ChooseCards(cards)).Cast<T>().ToList();
        }
        if(question is Choosing<SkillOption> options)
        {
            var card = CardAsking(question.Purpose)
                ?? throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(SkillOption), "no skill is being used, so there's no card to show its options on");
            return (IReadOnlyList<T>)await SkillPicks.ChooseOption(Screens.SwipeUp, options, card, CardDetails.Show);
        }
        if(question is Choosing<ActivateSkillRequest> skills)
        {
            IReadOnlyList<ActivateSkillRequest> next = [ await SkillPicks.ChooseSkill(Screens.SwipeUp, skills, ChooseSkillToResolveText, CardDetails.Show) ];
            return (IReadOnlyList<T>)next;
        }
        // Cards in play (members, units with their state): picked by their cards, the purpose and quantity kept
        if(typeof(T) == typeof(CardInPlay))
        {
            var inPlay = question.Offered.Cast<CardInPlay>().ToList();
            var cards = new Choosing<CardBase>(inPlay.Select(one => one.Card).ToList(), question.Quantity, question.Prompt, question.Purpose, question.CanCancel);
            if(cards.Offered.Count == 0) return [];
            var picked = await ChooseCards(cards);
            return picked.Select(card => inPlay.First(one => ReferenceEquals(one.Card, card))).Cast<T>().ToList();
        }
        // Anything else asked one of (e.g. the top or the bottom of the deck): a button each
        if(question.Maximum == 1 && question.Minimum == 1)
        {
            var buttons = question.Offered.Select(item => new Prompts.Option<T>(item?.ToString() ?? "", item)).ToList();
            return [ await Prompts.Choose(this, question.Prompt, buttons) ];
        }
        throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(T));
    }

    /// <summary>"Use this skill?": swipe its card up out of the row to use it, Cancel not to. Any other question: Yes or No.</summary>
    protected virtual Task<bool> AnswerConfirm(Confirmation question) => question.Purpose is ActivateSkillRequest activation
        ? SkillPicks.ConfirmSkill(Screens.SwipeUp, activation, ActivateSkillText, CardDetails.Show)
        : SkillPicks.YesOrNo(this, question, YesText, NoText);

    /// <summary>
    /// Cards to pick (never none): the game's card selection (cards on the field by their zones, the others on the card
    /// selection screen with their tags). None by default.
    /// </summary>
    protected virtual Task<IReadOnlyList<CardBase>> ChooseCards(Choosing<CardBase> question)
        => throw new UnansweredQuestion(question.Purpose, question.Prompt, typeof(CardBase), $"{GetType().Name} picks no cards yet (override {nameof(ChooseCards)})");

    /// <summary>The card whose skill asks a "choose one of": the player's skill being used unless the game says.</summary>
    protected virtual CardBase? CardAsking(IQuestionPurpose purpose) => ResolvingSkills.Current?.Card;

    [Export] public string ChooseSkillToResolveText { get; set; } = "Select the skill to resolve first";
    [Export] public string ActivateSkillText { get; set; } = "Select Skill to Activate";
    [Export] public string YesText { get; set; } = "Yes";
    [Export] public string NoText { get; set; } = "No";

    // Answered: the details shown while answering go, so they don't cover what the answer starts
    private T Answered<T>(T answer)
    {
        CardDetails.Hide();
        return answer;
    }

    private void EnsureActivated()
    {
        if(!activated) throw new InvalidOperationException($"{GetType().Name} was asked before it was activated");
    }
    #endregion

    #region Inspecting
    private void OnZoneInspected(IZoneView view)
    {
        if(view.Space is null) return;
        ShowList(((Node)view).Name, view.Space);
    }

    /// <summary>Lists <paramref name="zone"/>'s cards, titled <paramref name="title"/>; nothing when it's empty.</summary>
    protected void ShowList(string title, ICardSpace zone)
    {
        var cards = ZoneSnapshot.Of(zone).Cards.Select(card => card.Card).ToList();
        if(cards.Count == 0) return;
        listedZone = zone;
        CardListComponent.Show(title, cards);
    }

    // A tap that answers what is asked (e.g. choosing a zone) isn't also a look at the card
    private void OnCardInspected(IZoneView view, CardBase card)
    {
        if(view.Space is { } zone && InputBoard.Takes(new CardClicked(card, zone))) return;
        CardDetails.Show(new CardDetail(card, view.Space, GrantedSkills(view.Space)));
    }

    private void OnListedCardPressed(Card node)
    {
        // While the list offers cards or skills to pick (cards draggable), the pick shows what each card stands for instead
        if(CardListComponent.CardsDraggable) return;
        if(node.CurrentCard is { } card) CardDetails.Show(new CardDetail(card, listedZone, []));
    }

    /// <summary>Shows the details of the card <paramref name="node"/> shows, if any.</summary>
    protected void ShowDetails(Card node)
    {
        if(node.CurrentCard is { } card) CardDetails.Show(new CardDetail(card));
    }

    /// <summary>Skills a card in <paramref name="zone"/> got from effects: none until the game reads them.</summary>
    protected virtual IReadOnlyList<ISkill> GrantedSkills(ICardSpace? zone) => [];
    #endregion

    public override void _ExitTree()
    {
        Driver?.Dispose();
    }
}
