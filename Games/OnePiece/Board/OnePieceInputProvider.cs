using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Premade;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// The human player of One Piece (see InputProvider for what every game does). ChooseAction goes to the strategy or prompt of
/// what's asking: the main phase, the block step, the counter step.
/// </summary>
public partial class OnePieceInputProvider : InputProvider<OnePieceGameSession, OnePiecePlayArea, OnePieceBoardView>
{
    [Export] public string RedrawText { get; set; } = "Redraw";
    [Export] public string KeepText { get; set; } = "Keep";
    /// <summary>What a life card's trigger is answered with.</summary>
    [Export] public string UseTriggerText { get; set; } = "Activate";
    [Export] public string TriggerToHandText { get; set; } = "Add to Hand";

    /// <summary>The location tags on cards offered to pick (OnePieceCardTags.tres).</summary>
    [Export] public OnePieceCardTags CardTags { get; set; } = null!;
    protected override CardIndicators? LocationTags => CardTags;
    protected override CardTag? TagOf(CardBase card) => Input.TagOf(card);

    OnePieceCounterView CounterView = null!;

    // Made once the game is shown
    OnePieceInput Input = null!;
    OnePieceGivingDon givingDon = null!;
    OnePieceMakingRoom makingRoom = null!;
    OnePieceCounterPrompt counter = null!;

    public override void _Ready()
    {
        base._Ready();
        CounterView = GetNode<OnePieceCounterView>($"%{nameof(CounterView)}");
        CounterView.CardPressed += card => CardDetails.Show(new CardDetail(card));
    }

    protected override void OnShown(ArcDriver driver, OnePieceGameSession session)
    {
        Input = new(this, CounterView, CardTags);
        givingDon = new(Input);
        makingRoom = new(Input);
        counter = new(Input);
        // Each player's status bar, at their edge of the screen
        var (player, opponent) = Board.AreasOf(session);
        GetNode<OnePieceStatusBar>("%PlayerStatus").Follow(player, driver);
        GetNode<OnePieceStatusBar>("%OpponentStatus").Follow(opponent, driver);
    }

    // A life card lost is seen going to the hand, or as its trigger is asked (OnePieceTriggerStrategy)
    protected override bool ShowsLook(CardsLookedAtEvent looked) => looked.From is not Life;

    protected override IEnumerable<IQuestionStrategy> QuestionStrategies() =>
    [
        new OnePieceMakeRoomStrategy(makingRoom),
        new OnePieceDonStrategy(Input),
        new OnePieceReturnDonStrategy(Input),
        new TwoOptionsQuestionStrategy(Views.CardPrompt),
        new FieldCardQuestionStrategy(Views.FieldSelect, Input.OnField),
        new CardSelectQuestionStrategy(Views.CardSelect, Input.TagOf),
    ];

    protected override IEnumerable<IConfirmationStrategy> ConfirmationStrategies() =>
    [
        new OnePieceRedrawStrategy(Input, RedrawText, KeepText),
        new OnePieceTriggerStrategy(Input, GetNode<CardSlot>("%Resolution"), UseTriggerText, TriggerToHandText),
    ];

    protected override async Task<Request> Act(ActionChoice offered, IActionMoment where) => where switch
    {
        OnePieceMainPhase => await new OnePieceMainPhaseStrategy(Input, givingDon, makingRoom, offered).Answer(),
        OpenWindow { About: OnePieceBattle battle } open when open.Window.IsSame(OnePieceBattleRunner.BlockStep)
            => await new OnePieceBlockPrompt(Input, offered, battle).Answer(),
        OpenWindow open when open.Window.IsSame(OnePieceBattleRunner.CounterStep) => await counter.Answer(offered, open),
        _ => await base.Act(offered, where),
    };
}
