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
/// phase or window asking: ride, main, attack, the guard step. Long pressing a vanguard lists its soul.
/// </summary>
public partial class VanguardInputProvider : InputProvider<VanguardGameSession, VanguardPlayArea, VanguardBoardView>
{
    VanguardTriggerSelectView TriggerSelect = null!;
    VanguardGuardView GuardView = null!;

    /// <summary>The location tags on cards offered to pick (VanguardCardTags.tres).</summary>
    [Export] public VanguardCardTags CardTags { get; set; } = null!;

    // Made once the game is shown
    VanguardInput Input = null!;
    VanguardGuardPrompt guard = null!;

    public override void _Ready()
    {
        base._Ready();
        TriggerSelect = GetNode<VanguardTriggerSelectView>($"%{nameof(TriggerSelect)}");
        TriggerSelect.CardPressed += card => CardDetails.Show(new CardDetail(card));
        GuardView = GetNode<VanguardGuardView>($"%{nameof(GuardView)}");
        GuardView.CardPressed += card => CardDetails.Show(new CardDetail(card));
        if(CardTags is null) throw new InvalidOperationException($"{GetPath()}: set {nameof(CardTags)} (VanguardCardTags.tres)");
        CardTags.EnsureComplete();
    }

    // The hint is the player's play area's (each play area scene has one under its phase label)
    protected override InputHintLabel? HintLabel() => Board.PlayerArea.Descendants<InputHintLabel>().FirstOrDefault();

    protected override void OnShown(ArcDriver driver, VanguardGameSession session)
    {
        Input = new(this, TriggerSelect, GuardView, CardTags);
        guard = new(Input);
        TriggerSelect.Attach(InputBoard, driver, Board);
        driver.LongPressed += OnLongPressed;
    }

    protected override IEnumerable<IQuestionStrategy> QuestionStrategies() =>
    [
        new VanguardMulliganStrategy(Input),
        new VanguardTriggerStrategy(TriggerSelect),
        new CardByZoneQuestionStrategy(Views.FieldSelect, Input.CircleOf),
        new CounterBlastStrategy(Input),
        new CounterChargeStrategy(Input),
        new HealStrategy(Input),
        new CardSelectQuestionStrategy(Views.CardSelect, Input.TagOf),
    ];

    protected override async Task<Request> Act(ActionChoice offered, object where) => where switch
    {
        RidePhase => await new VanguardRidePhaseStrategy(Input, offered).Answer(),
        VanguardMainPhase => await new VanguardMainPhaseStrategy(Input, offered).Answer(),
        VanguardAttackPhase => await new VanguardAttackPhaseStrategy(Input, offered).Answer(),
        OpenWindow open when open.Window.IsSame(VanguardAttackPhase.GuardStep) => await guard.Answer(offered, open),
        _ => await base.Act(offered, where),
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
