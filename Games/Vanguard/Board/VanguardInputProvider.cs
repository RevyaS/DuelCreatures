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
using ArC.CardGames.Stats;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// The human player of Vanguard (see InputProvider for what every game does). ChooseAction goes to the strategy of the
/// phase or window asking: ride, stride, main, attack, the guard step. Long pressing a vanguard lists its soul.
/// </summary>
public partial class VanguardInputProvider : InputProvider<VanguardGameSession, VanguardPlayArea, VanguardBoardView>
{
    VanguardTriggerSelectView TriggerSelect = null!;
    VanguardGuardView GuardView = null!;

    /// <summary>The mulligan's prompt.</summary>
    [Export] public string MulliganText { get; set; } = "Select Cards to Mulligan";

    /// <summary>The location tags on cards offered to pick (VanguardCardTags.tres).</summary>
    [Export] public VanguardCardTags CardTags { get; set; } = null!;
    protected override CardIndicators? LocationTags => CardTags;
    protected override CardTag? TagOf(CardBase card) => Input.TagOf(card);

    // Made once the game is shown
    VanguardInput Input = null!;
    VanguardGuardPrompt guard = null!;

    public override void _Ready()
    {
        base._Ready();
        TriggerSelect = GetNode<VanguardTriggerSelectView>($"%{nameof(TriggerSelect)}");
        GuardView = GetNode<VanguardGuardView>($"%{nameof(GuardView)}");
        GuardView.CardPressed += card => CardDetails.Show(new CardDetail(card, Session.Game.Board.FindZoneOf(card), []));
    }

    protected override void OnShown(ArcDriver driver, VanguardGameSession session)
    {
        Input = new(this, TriggerSelect, GuardView, CardTags);
        guard = new(Input);
        TriggerSelect.Attach(InputBoard, Board.Powers);
        GuardView.Attach(Board, driver, PlayArea);
        driver.LongPressed += OnLongPressed;
    }

    protected override IEnumerable<IQuestionStrategy> QuestionStrategies() =>
    [
        new MulliganStrategy(Views.CardSelect, Input.TagOf, MulliganText, () => Input.GoesFirst),
        new VanguardTriggerStrategy(TriggerSelect),
        new GiftStrategy(GetNode<GiftSelectView>("%GiftSelect"), Views.FieldSelect),
        new CardByZoneQuestionStrategy(Views.FieldSelect, Input.CircleOf),
        new CounterBlastStrategy(Input),
        new CounterChargeStrategy(Input),
        new HealStrategy(Input),
        new CardSelectQuestionStrategy(Views.CardSelect, Input.TagOf),
    ];

    protected override async Task<Request> Act(ActionChoice offered, IActionMoment where) => where switch
    {
        RidePhase => await new VanguardRidePhaseStrategy(Input, offered).Answer(),
        StrideStep => await new VanguardStrideStepStrategy(Input, offered).Answer(),
        VanguardMainPhase => await new VanguardMainPhaseStrategy(Input, offered).Answer(),
        VanguardAttackPhase => await new VanguardAttackPhaseStrategy(Input, offered).Answer(),
        OpenWindow open when open.Window.IsSame(VanguardAttackPhase.GuardStep) => await guard.Answer(offered, open),
        _ => await base.Act(offered, where),
    };

    // Damage turned face down paid a Counter Blast; a G unit or G guardian turned face up was used
    protected override bool IsSpent(ICardSpace zone, CardBase card) => zone switch
    {
        DamageZone => !card.IsFaceUp,
        GZone => zone.IsSame(PlayArea.GZone) && card.IsFaceUp,
        _ => false,
    };

    // Long pressing a vanguard lists its soul (unless the long press answers what is asked)
    private void OnLongPressed(IZoneView view, CardBase? card)
    {
        if(view.Space is not Vanguard vanguard) return;
        if(card is not null && InputBoard.Takes(new CardLongPressed(card, vanguard))) return;
        var own = vanguard.IsSame(PlayArea.Vanguard);
        var area = own ? PlayArea : OpponentPlayArea;
        Inspector.List(own ? "Soul" : "Opponent's Soul", area.Soul);
    }
}
