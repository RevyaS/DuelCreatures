using ArC.CardGames;
using ArC.CardGames.Flow;
using ArC.CardGames.Rules;
using ArC.CardGames.Skills;
using ArC.CardGames.Stats;
using ArC.CardGames.Actions;
using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using Godot;
using Orientation = ArC.CardGames.Components.Orientation;

/// <summary>
/// Vanguard's presentation (see GamePresentation): its moves, sounds, volumes and holds. The shared settings (who gets
/// animations/Sfx, flips, shuffles, ...) are in PresentationConfig.
/// </summary>
public sealed class VanguardPresentation : GamePresentation
{
    // Drive/damage check "reveal" hold, separate from animations
    public BoardSide CheckReveal { get; init; } = BoardSide.Both;
    public float CheckRevealHold { get; init; } = 0.4f;

    // How long each guard stays readable on the guardian circle before the battle goes on
    // (your own are placed by you, so by default only the opponent's hold)
    public BoardSide GuardReveal { get; init; } = BoardSide.Opponent;
    public float GuardRevealHold { get; init; } = 0.8f;

    /// <summary>The scene of a grade (res:// path).</summary>
    public const string GradeBadge = "res://Games/Vanguard/Cards/GradeBadge.tscn";
    public const string CriticalBadge = "res://Games/Vanguard/Cards/CriticalBadge.tscn";

    public override IReadOnlyList<FieldStat> FieldStats { get; } =
    [
        FieldStat.Badge(card => (card as VanguardCard)?.Grade, GradeBadge).At(StatPlace.FooterTopLeft, overflow: 0.5f),
        FieldStat.Of(VanguardStats.Power),
        // Nearly every unit has 1: only more is worth showing
        FieldStat.Badge(VanguardStats.Critical, CriticalBadge, from: 2).At(StatPlace.FooterBottomLeft, overflow: 0.5f),
    ];

    public override IReadOnlyDictionary<CardMove, Transition> Moves { get; } = new Dictionary<CardMove, Transition>
    {
        [VanguardMoves.DeckToTriggerZone] = new(0.30f, Easing.EaseOut),
        [VanguardMoves.TriggerToDamage]   = new(0.35f, Easing.EaseInOut),
        [VanguardMoves.ToDropZone]        = new(0.30f, Easing.EaseIn, Stagger: 0.05f),
        [VanguardMoves.GuardToDropZone]   = new(0.30f, Easing.EaseIn, Stagger: 0.05f),
        [VanguardMoves.ToGuardZone]       = new(0.30f, Easing.EaseOut, Stagger: 0.06f),
        [VanguardMoves.ToUnitCircle]      = new(0.30f, Easing.EaseOut),
        [VanguardMoves.ToSoul]            = new(0.30f, Easing.EaseIn, Stagger: 0.06f),
        [VanguardMoves.Stride]            = new(0.45f, Easing.EaseInOut),
        [VanguardMoves.ToGZone]           = new(0.35f, Easing.EaseInOut, Stagger: 0.05f),
        [VanguardMoves.Legion]            = new(0.45f, Easing.EaseInOut),
    };

    private const string SfxPath = "res://Assets/Vanguard/Sfx/";
    public override IReadOnlyDictionary<SfxCue, string> SfxStreams { get; } = new Dictionary<SfxCue, string>
    {
        [VanguardSfx.Ride] = SfxPath + "ride.ogg",
        [VanguardSfx.Stride] = SfxPath + "stride.ogg",
        [VanguardSfx.GUnitReturned] = SfxPath + "stride_return.ogg",
        [VanguardSfx.LegionSearch] = SfxPath + "legion_search.ogg",
        [VanguardSfx.Legion] = SfxPath + "legion_shine.ogg",
        [VanguardSfx.Gift] = SfxPath + "gift.ogg",
        [VanguardSfx.Call] = SfxPath + "call.ogg",
        [VanguardSfx.Target] = SfxPath + "target.ogg",
        [VanguardSfx.TurnChange] = SfxPath + "turn_change.ogg",
        [VanguardSfx.PhaseChange] = SfxPath + "phase_change.ogg",
        [VanguardSfx.Select] = SfxPath + "select.ogg",
        [VanguardSfx.Cancel] = SfxPath + "cancel.ogg",
        [VanguardSfx.PhaseChangeButton] = SfxPath + "button_next_phase.ogg",
        [VanguardSfx.PowerUp] = SfxPath + "power_up.ogg",
        [VanguardSfx.CriticalUp] = SfxPath + "trigger_critical.ogg",
        [VanguardSfx.SkillActivated] = SfxPath + "skill.ogg",
        [VanguardSfx.CardsStand] = SfxPath + "card_stand.ogg",
        [VanguardSfx.CardMoved] = SfxPath + "card_move.ogg",
        [VanguardSfx.DamageFlipped] = SfxPath + "card_turn.ogg",
        [VanguardSfx.Retired] = SfxPath + "card_drop.ogg",
        [VanguardSfx.Guard] = SfxPath + "card_put.ogg",
        [VanguardSfx.Sentinel] = SfxPath + "sentinel.ogg",
        [VanguardSfx.PowerCount] = SfxPath + "power_count.ogg",
        [VanguardSfx.AttackFailed] = SfxPath + "attack_fail.ogg",
        [VanguardSfx.DamageTaken] = SfxPath + "damage_added.ogg",
        [VanguardSfx.CardChecked] = SfxPath + "card_turn.ogg",
        [VanguardSfx.TriggerRevealed] = SfxPath + "trigger_get.ogg",
        [VanguardSfx.DamageHealed] = SfxPath + "trigger_heal.ogg",
        [VanguardSfx.StandTrigger] = SfxPath + "trigger_stand.ogg",
        [VanguardSfx.Victory] = SfxPath + "fight_victory.ogg",
        [VanguardSfx.Defeat] = SfxPath + "fight_lose.ogg",
    };

    // Every use of Next Phase, whatever the phase
    public override IReadOnlyDictionary<BoardButton, SfxCue> ButtonSounds { get; } = new Dictionary<BoardButton, SfxCue>
    {
        [BoardButton.NextPhase] = VanguardSfx.PhaseChangeButton,
    };

    public override IReadOnlyDictionary<PromptButton, SfxCue> PromptSounds { get; } = new Dictionary<PromptButton, SfxCue>
    {
        [PromptButton.Ok] = VanguardSfx.Select,
        [PromptButton.Cancel] = VanguardSfx.Cancel,
    };

    public override SfxCue? SoundOfResult(bool playerWins) => playerWins ? VanguardSfx.Victory : VanguardSfx.Defeat;

    // Sfx cue -> how loud it plays, as a ratio of its file's volume (0 silent, 1 as recorded, 2 twice as loud);
    // cues left out play at 1
    public override IReadOnlyDictionary<SfxCue, float> SfxBalance { get; } = new Dictionary<SfxCue, float>
    {
        // Recorded about twice as loud as the rest
        [VanguardSfx.Victory] = 0.5f,
    };

    // Cues that come in bursts (the opening draws, several power ups at once): how close together each may play
    public override IReadOnlyDictionary<SfxCue, SfxSpacing> SfxSpacings { get; } = new Dictionary<SfxCue, SfxSpacing>
    {
        [CommonSfx.Draw] = new(Gap: 0.08f, MaxWaiting: 5),
        [VanguardSfx.PowerUp] = new(Gap: 0.2f, MaxWaiting: 2),
        [VanguardSfx.CriticalUp] = new(Gap: 0.2f, MaxWaiting: 2),
        [VanguardSfx.DamageFlipped] = new(Gap: 0.1f, MaxWaiting: 2),
        // Several cards at once make one sound
        [VanguardSfx.CardsStand] = new(Gap: 0.2f, MaxWaiting: 0),
        [VanguardSfx.CardMoved] = new(Gap: 0.2f, MaxWaiting: 0),
        [VanguardSfx.Retired] = new(Gap: 0.2f, MaxWaiting: 0),
    };

    /// <summary>How each kind of Vanguard move looks and sounds.</summary>
    public override MoveRules ShowMoves(MoveRules moves) => moves
        // A ride or a call is one kind of play (PlayUnitRequest), told apart by where its cards go. A ride (a superior
        // ride too): the new vanguard onto its circle (sounded), the old one into the soul. A call: the called card onto
        // its circle (sounded), an overcalled unit into the drop zone
        .Animate<PlayUnitRequest, ICardSpace, Soul>(VanguardMoves.ToSoul)
        .Animate<PlayUnitRequest, ICardSpace, DropZone>(VanguardMoves.ToDropZone)
        // A stride: from the G zone, over the vanguard; back at the end of the turn
        .Animate<PlayUnitRequest, GZone, Vanguard>(VanguardMoves.Stride)
        .Sound<PlayUnitRequest, GZone, Vanguard>(VanguardSfx.Stride)
        .Animate<IMoveReason, Vanguard, GZone>(VanguardMoves.ToGZone)
        .Sound<IMoveReason, Vanguard, GZone>(VanguardSfx.GUnitReturned)
        .Animate<ReturnGUnitRequest>(VanguardMoves.ToUnitCircle)
        .Animate<PlayUnitRequest>(VanguardMoves.ToUnitCircle)
        .Sound<PlayUnitRequest, ICardSpace, Vanguard>(VanguardSfx.Ride)
        .Sound<PlayUnitRequest, ICardSpace, RearGuard>(VanguardSfx.Call)
        // The mate leaves the deck; how it joins the vanguard is LegionMates'
        .Sound<LegionRequest>(VanguardSfx.LegionSearch)
        // A Protect I into the hand; the gifts that mark or add a circle are ImaginaryGifts'
        .Sound<GainGiftRequest, ICardSpace, Hand>(VanguardSfx.Gift)
        .Animate<ForerunnerRequest>(VanguardMoves.ToUnitCircle)
        .Animate<SwapCardsRequest<VanguardCard>>(VanguardMoves.ToUnitCircle)
        .Sound<SwapCardsRequest<VanguardCard>>(VanguardSfx.CardMoved)
        .Animate<RetireRequest>(VanguardMoves.ToDropZone)
        .Sound<RetireRequest>(VanguardSfx.Retired)
        .Animate<CallGuardianRequest>(VanguardMoves.ToGuardZone)
        .Sound<CallGuardianRequest>(VanguardSfx.Guard)
        // A G guardian: the heal trigger discarded for it, then itself
        .Animate<CallGGuardianRequest, ICardSpace, DropZone>(VanguardMoves.ToDropZone)
        .Animate<CallGGuardianRequest>(VanguardMoves.ToGuardZone)
        .Sound<CallGGuardianRequest, GZone, GuardZone>(VanguardSfx.Guard)
        .Animate<InterceptRequest>(VanguardMoves.ToGuardZone)
        .Sound<InterceptRequest>(VanguardSfx.Guard)
        // After the battle the guardians go, and a hit rear-guard; a check reveals a card, then the check sends it on
        .Animate<ClearGuardiansRequest, GuardZone, GZone>(VanguardMoves.ToGZone)
        .Animate<ClearGuardiansRequest>(VanguardMoves.GuardToDropZone)
        .Animate<HitRearGuardRequest>(VanguardMoves.ToDropZone)
        .Sound<HitRearGuardRequest>(VanguardSfx.Retired)
        .Animate<CheckTopCardRequest>(VanguardMoves.DeckToTriggerZone)
        .Sound<CheckTopCardRequest>(VanguardSfx.CardChecked)
        .Animate<MoveFromRequest, TriggerZone, DamageZone>(VanguardMoves.TriggerToDamage)
        .Sound<MoveFromRequest, TriggerZone, DamageZone>(VanguardSfx.DamageTaken)
        .Animate<MoveFromRequest, DamageZone, DropZone>(VanguardMoves.ToDropZone)
        .Sound<MoveFromRequest, DamageZone, DropZone>(VanguardSfx.DamageHealed)
        // Held to be read: drive and damage checks, and the opponent's guards
        .Hold<CheckTopCardRequest>(CheckRevealHold, CheckReveal)
        .Hold<CallGuardianRequest>(GuardRevealHold, GuardReveal)
        .Hold<CallGGuardianRequest>(GuardRevealHold, GuardReveal)
        .Hold<InterceptRequest>(GuardRevealHold, GuardReveal);

    /// <summary>
    /// Every sound a Vanguard game makes on its own, by event (the player's buttons and the attack target sound from their input;
    /// what a card's own move sounds like (a ride, a call, damage, ...) from the moves, above).
    /// </summary>
    public override BoardSounds Sounds(BoardSounds sounds) => sounds
        .Common()
        .On<TurnStartedEvent>(VanguardSfx.TurnChange)
        .On<PhaseStartedEvent>(VanguardSfx.PhaseChange, started => started.Phase is VanguardAttackPhase)
        // The Stand Phase and skills; a stand trigger has its own
        .On<TurnRequest>(VanguardSfx.CardsStand, turned => turned.Orientation == Orientation.VERTICAL && !IsByTrigger(turned), turned => sounds.AreaOf(turned.Space))
        .On<TurnRequest>(VanguardSfx.StandTrigger, turned => turned.Orientation == Orientation.VERTICAL && IsByTrigger(turned), turned => sounds.AreaOf(turned.Space))
        // Counter Blast and Counter Charge
        .On<FlipRequest>(VanguardSfx.DamageFlipped, flipped => flipped.Space is DamageZone, flipped => sounds.AreaOf(flipped.Space))
        .On<AttackRequest>(VanguardSfx.Target)
        // A perfect guard's comes with its cut-in, once its skill is paid for (PerfectGuards)
        .On<CallGuardianRequest>(VanguardSfx.Sentinel, called => called.Guardian.Has(VanguardKeyword.SENTINEL) && !called.Guardian.IsPerfectGuard)
        // A hit is heard as the unit's power counts down (BattlePowers)
        .On<AttackMissedEvent>(VanguardSfx.AttackFailed, where: missed => missed.AttackerArea)
        .On<CheckTopCardRequest>(VanguardSfx.TriggerRevealed, check => check.Card is VanguardCard { Trigger: not VanguardTrigger.NONE }, check => sounds.AreaOf(check.Check.Zone!))
        .On<SkillUseStartedEvent>(VanguardSfx.SkillActivated, where: started => started.Run.PlayArea)
        // A power up, not a guard's shield, a boost or a Legion mate's power (the battle shows those)
        .On<StatChangedEvent<int>>(VanguardSfx.PowerUp, changed => changed.Which.IsSame(VanguardStats.Power)
            && changed.New > changed.Old && changed.Cause is not (GuardShieldRequest or AttackRequest))
        .On<StatChangedEvent<int>>(VanguardSfx.CriticalUp, changed => changed.Which.IsSame(VanguardStats.Critical) && changed.New > changed.Old);

    private static bool IsByTrigger(Request request) => request.By is Origin.ByProcedure { Procedure: TriggerCheck };

    // Drive checks into the hand, cards returned to the hand or deck: the shared hand and deck moves (MoveRules' defaults)

}

// Vanguard's own card movements (the shared ones are in CardMoves)
public static class VanguardMoves
{
    public static readonly CardMove DeckToTriggerZone = new(nameof(DeckToTriggerZone));
    public static readonly CardMove TriggerToDamage = new(nameof(TriggerToDamage));
    public static readonly CardMove ToDropZone = new(nameof(ToDropZone));
    public static readonly CardMove GuardToDropZone = new(nameof(GuardToDropZone));
    public static readonly CardMove ToGuardZone = new(nameof(ToGuardZone));
    public static readonly CardMove ToUnitCircle = new(nameof(ToUnitCircle));
    public static readonly CardMove ToSoul = new(nameof(ToSoul));
    public static readonly CardMove Stride = new(nameof(Stride));
    public static readonly CardMove ToGZone = new(nameof(ToGZone));
    public static readonly CardMove Legion = new(nameof(Legion));
}

public static class VanguardSfx
{
    public static readonly SfxCue Ride = new(nameof(Ride));
    public static readonly SfxCue Stride = new(nameof(Stride));
    /// <summary>A G unit goes back to the G zone.</summary>
    public static readonly SfxCue GUnitReturned = new(nameof(GUnitReturned));
    /// <summary>A Legion mate leaves the deck, then joins the vanguard.</summary>
    public static readonly SfxCue LegionSearch = new(nameof(LegionSearch));
    public static readonly SfxCue Legion = new(nameof(Legion));
    /// <summary>A player gets an Imaginary Gift.</summary>
    public static readonly SfxCue Gift = new(nameof(Gift));
    public static readonly SfxCue Call = new(nameof(Call));
    public static readonly SfxCue Target = new(nameof(Target));
    public static readonly SfxCue TurnChange = new(nameof(TurnChange));
    public static readonly SfxCue PhaseChange = new(nameof(PhaseChange));
    /// <summary>A prompt's OK, and its Cancel.</summary>
    public static readonly SfxCue Select = new(nameof(Select));
    public static readonly SfxCue Cancel = new(nameof(Cancel));
    public static readonly SfxCue PhaseChangeButton = new(nameof(PhaseChangeButton));
    public static readonly SfxCue PowerUp = new(nameof(PowerUp));
    public static readonly SfxCue CriticalUp = new(nameof(CriticalUp));
    public static readonly SfxCue SkillActivated = new(nameof(SkillActivated));
    public static readonly SfxCue CardsStand = new(nameof(CardsStand));
    /// <summary>Rear-guards swap places.</summary>
    public static readonly SfxCue CardMoved = new(nameof(CardMoved));
    public static readonly SfxCue DamageFlipped = new(nameof(DamageFlipped));
    public static readonly SfxCue Retired = new(nameof(Retired));
    public static readonly SfxCue Guard = new(nameof(Guard));
    public static readonly SfxCue Sentinel = new(nameof(Sentinel));
    /// <summary>The powers of a battle count up as they show, or down to 0 on a hit (BattlePowers).</summary>
    public static readonly SfxCue PowerCount = new(nameof(PowerCount));
    public static readonly SfxCue AttackFailed = new(nameof(AttackFailed));
    /// <summary>A checked card arrives in the damage zone.</summary>
    public static readonly SfxCue DamageTaken = new(nameof(DamageTaken));
    /// <summary>A drive or damage check turns a card up.</summary>
    public static readonly SfxCue CardChecked = new(nameof(CardChecked));
    /// <summary>The checked card is a trigger.</summary>
    public static readonly SfxCue TriggerRevealed = new(nameof(TriggerRevealed));
    public static readonly SfxCue DamageHealed = new(nameof(DamageHealed));
    public static readonly SfxCue StandTrigger = new(nameof(StandTrigger));
    public static readonly SfxCue Victory = new(nameof(Victory));
    public static readonly SfxCue Defeat = new(nameof(Defeat));
}
