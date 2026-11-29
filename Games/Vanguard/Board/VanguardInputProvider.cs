using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;
using ArC.CardGames.Stats;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// The human player of Vanguard (see InputProvider for what every game does). ChooseAction goes to the strategy of the
/// phase or window asking: ride, main, attack, the guard step. Its own questions (the mulligan, triggers, circles with
/// Vanguard's hints, cards to pick) go to VanguardChoices; a superior call is placed on the enlarged field. Long pressing
/// a vanguard lists its soul; sounds follow the game.
/// </summary>
public partial class VanguardInputProvider : InputProvider<VanguardGameSession, VanguardPlayArea, VanguardBoardView>, IPlayerInput
{
    SelectFromCardList SelectFromCardListComponent = null!;
    SelectCardsComponent SelectCardsComponent = null!;
    VanguardTriggerSelectScreen TriggerSelect = null!;
    VanguardGuardScreen GuardScreen = null!;

    /// <summary>The location tags on cards offered to pick (VanguardCardTags.tres).</summary>
    [Export] public VanguardCardTags CardTags { get; set; } = null!;

    VanguardInput? input;
    VanguardChoices? choices;
    VanguardGuardPrompt? guard;

    public override void _Ready()
    {
        base._Ready();
        SelectFromCardListComponent = GetNode<SelectFromCardList>($"%{nameof(SelectFromCardListComponent)}");
        SelectCardsComponent = GetNode<SelectCardsComponent>($"%{nameof(SelectCardsComponent)}");
        TriggerSelect = GetNode<VanguardTriggerSelectScreen>($"%{nameof(TriggerSelect)}");
        TriggerSelect.CardPressed += card => CardDetails.Show(new CardDetail(card));
        GuardScreen = GetNode<VanguardGuardScreen>($"%{nameof(GuardScreen)}");
        GuardScreen.CardPressed += card => CardDetails.Show(new CardDetail(card));
        if(CardTags is null) throw new InvalidOperationException($"{GetPath()}: set {nameof(CardTags)} (VanguardCardTags.tres)");
        CardTags.EnsureComplete();
        // A card offered to pick (a heal, a soul blast, the mulligan): its details, to read before picking
        SelectFromCardListComponent.CardPressed += node => ShowDetails(node);
        SelectCardsComponent.CardPressed += node => ShowDetails(node);
    }

    // The hint is the player's play area's (each play area scene has one under its phase label)
    protected override InputHintLabel? HintLabel() => Board.PlayerArea.Descendants<InputHintLabel>().FirstOrDefault();

    protected override void OnShown(ArcDriver driver, VanguardGameSession session)
    {
        TriggerSelect.Attach(InputBoard, driver, Board);
        driver.LongPressed += OnLongPressed;
    }

    protected override void OnActivated()
    {
        var presentation = new PresentationContext(Presenter, Board.Sfx, BoardSide.Player);
        input = new(this, InputBoard, presentation, this, SelectFromCardListComponent, SelectCardsComponent, CardListComponent,
            Screens.FieldSelect, Screens.CardSelect, Screens.SwipeUp, TriggerSelect, GuardScreen,
            () => Session, ResolvingSkills, CardTags, CardDetails.Show);
        choices = new(input);
        guard = new(input);
    }

    protected override void OnSkillStarted(SkillRun run) => Cue(VanguardSfx.SkillActivated);

    // Sounds for what the game does
    protected override IEnumerable<IDisposable> Subscribe(EventBus eventBus) =>
    [
        eventBus.Subscribe<PhaseStartedEvent>(phaseStarted => {
            if(phaseStarted.Phase is VanguardAttackPhase or EndPhase) {
                Cue(VanguardSfx.PhaseChange);
            }
        }),
        eventBus.Subscribe<DeckShuffledEvent>(_ => {
            Cue(VanguardSfx.Shuffle);
        }),
        eventBus.Subscribe<CardsMoved>(cardsMoved => {
            // A draw's reason is its DrawRequest; the mulligan draws (the opening hand, the redraw) are its phase's
            if(cardsMoved.From is Deck && cardsMoved.To is Hand
                && cardsMoved.Reason is DrawRequest or PhaseProcedure { Phase: MulliganPhase }) {
                Cue(VanguardSfx.Draw);
            }
        }),
        eventBus.Subscribe<StatChanged<int>>(statChanged => {
            if(ReferenceEquals(statChanged.Which, VanguardStats.Power)
                && statChanged.New > statChanged.Old
                && statChanged.Cause is not GuardShieldRequest
                && statChanged.Cause is not BoostRequest) {
                Cue(VanguardSfx.PowerUp);
            }
        }),
    ];

    // A sound for something the game did: played in step with the board (ArC runs ahead of what is shown), so e.g. the
    // second drive check's power up sounds when that check is shown, not together with the first
    private void Cue(SfxCue cue)
    {
        if(input is not { } current) return;
        current.Presentation.Present(() => current.Presentation.PlaySfx(cue));
    }

    #region Questions
    protected override async Task<Request> Act(Offered offered, object where) => where switch
    {
        RidePhase => await new VanguardRidePhaseStrategy(input!, offered).Answer(),
        VanguardMainPhase => await new VanguardMainPhaseStrategy(input!, offered).Answer(),
        VanguardAttackPhase => await new VanguardAttackPhaseStrategy(input!, offered).Answer(),
        OpenWindow open when ReferenceEquals(open.Window, VanguardAttackPhase.GuardStep) => await guard!.Answer(offered, open),
        _ => await base.Act(offered, where),
    };

    protected override async Task<IReadOnlyList<T>> Answer<T>(Choosing<T> question)
        => await choices!.TryChoose(question) ?? await base.Answer(question);

    protected override Task<IReadOnlyList<CardBase>> ChooseCards(Choosing<CardBase> question) => choices!.ChooseCards(question);

    /// <summary>Cards onto circles in one answer (a superior call): placed on the enlarged field (FieldSelectScreen).</summary>
    public async Task<IReadOnlyList<Placement<TCard, TSpace>>> Assign<TCard, TSpace>(Assigning<TCard, TSpace> question)
        where TCard : CardBase
        where TSpace : class, ISingleSpace, ICardDestination<TCard>
    {
        await Presenter.WhenIdle();
        return question.Expect(await ResolvingSkills.Asking(() => Screens.FieldSelect.Assign(question)));
    }
    #endregion

    // Long pressing a vanguard lists its soul (unless the long press answers what is asked)
    private void OnLongPressed(IZoneView view, CardBase? card)
    {
        if(view.Space is not Vanguard vanguard) return;
        if(card is not null && InputBoard.Takes(new CardLongPressed(card, vanguard))) return;
        var own = ReferenceEquals(vanguard, PlayArea.Vanguard);
        var area = own ? PlayArea : OpponentPlayArea;
        ShowList(own ? "Soul" : "Opponent's Soul", area.Soul);
    }
}
