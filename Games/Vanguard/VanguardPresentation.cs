using ArC.CardGames;
using ArC.CardGames.Flow;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Rules;
using ArC.CardGames.Skills;
using ArC.CardGames.Stats;
using ArC.CardGames.Actions;
using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using Godot;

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
    };

    private const string SfxPath = "res://Assets/Vanguard/Sfx/";
    public override IReadOnlyDictionary<SfxCue, string> SfxStreams { get; } = new Dictionary<SfxCue, string>
    {
        [VanguardSfx.Ride] = SfxPath + "ride.ogg",
        [VanguardSfx.Call] = SfxPath + "call.ogg",
        [VanguardSfx.Target] = SfxPath + "target.ogg",
        [VanguardSfx.PhaseChange] = SfxPath + "phase_change.ogg",
        [VanguardSfx.PhaseChangeButton] = SfxPath + "button_next_phase.ogg",
        [VanguardSfx.PowerUp] = SfxPath + "power_up.ogg",
        [VanguardSfx.CriticalUp] = SfxPath + "trigger_critical.ogg",
        [CommonSfx.Draw] = SfxPath + "card_draw.ogg",
        [CommonSfx.Shuffle] = SfxPath + "deck_shuffle.ogg",
        [VanguardSfx.SkillActivated] = SfxPath + "skill.ogg",
    };

    // Every use of Next Phase, whatever the phase
    public override IReadOnlyDictionary<BoardButton, SfxCue> ButtonSounds { get; } = new Dictionary<BoardButton, SfxCue>
    {
        [BoardButton.NextPhase] = VanguardSfx.PhaseChangeButton,
    };

    // Sfx cue -> how loud it plays, as a ratio of its file's volume (0 silent, 1 as recorded, 2 twice as loud);
    // cues left out play at 1
    public override IReadOnlyDictionary<SfxCue, float> SfxBalance { get; } = new Dictionary<SfxCue, float>
    {
    };

    // Cues that come in bursts (the opening draws, several power ups at once): how close together each may play
    public override IReadOnlyDictionary<SfxCue, SfxSpacing> SfxSpacings { get; } = new Dictionary<SfxCue, SfxSpacing>
    {
        [CommonSfx.Draw] = new(Gap: 0.08f, MaxWaiting: 5),
        [VanguardSfx.PowerUp] = new(Gap: 0.2f, MaxWaiting: 2),
        [VanguardSfx.CriticalUp] = new(Gap: 0.2f, MaxWaiting: 2),
    };

    /// <summary>How each kind of Vanguard move looks and sounds.</summary>
    public override MoveRules ShowMoves(MoveRules moves) => moves
        // A ride or a call is one kind of play (PlayUnitRequest), told apart by where its cards go. A ride (a superior
        // ride too): the new vanguard onto its circle (sounded), the old one into the soul. A call: the called card onto
        // its circle (sounded), an overcalled unit into the drop zone
        .Animate<PlayUnitRequest, ICardSpace, Soul>(VanguardMoves.ToSoul)
        .Animate<PlayUnitRequest, ICardSpace, DropZone>(VanguardMoves.ToDropZone)
        .Animate<PlayUnitRequest>(VanguardMoves.ToUnitCircle)
        .Sound<PlayUnitRequest, ICardSpace, Vanguard>(VanguardSfx.Ride)
        .Sound<PlayUnitRequest, ICardSpace, RearGuard>(VanguardSfx.Call)
        .Animate<ForerunnerRequest>(VanguardMoves.ToUnitCircle)
        .Animate<SwapCardsRequest<VanguardCard>>(VanguardMoves.ToUnitCircle)
        .Animate<RetireRequest>(VanguardMoves.ToDropZone)
        .Animate<CallGuardianRequest>(VanguardMoves.ToGuardZone)
        .Animate<InterceptRequest>(VanguardMoves.ToGuardZone)
        // After the battle the guardians go, and a hit rear-guard; a check reveals a card, then its trigger check sends it on
        .Animate<ClearGuardiansRequest>(VanguardMoves.GuardToDropZone)
        .Animate<HitRearGuardRequest>(VanguardMoves.ToDropZone)
        .Animate<CheckTopCardRequest>(VanguardMoves.DeckToTriggerZone)
        .Animate<TriggerCheck, TriggerZone, DamageZone>(VanguardMoves.TriggerToDamage)
        .Animate<TriggerCheck, DamageZone, DropZone>(VanguardMoves.ToDropZone)
        // Held to be read: drive and damage checks, and the opponent's guards
        .Hold<CheckTopCardRequest>(CheckRevealHold, CheckReveal)
        .Hold<CallGuardianRequest>(GuardRevealHold, GuardReveal)
        .Hold<InterceptRequest>(GuardRevealHold, GuardReveal);

    /// <summary>
    /// Every sound a Vanguard game makes on its own, by event (the player's buttons and the attack target sound from their input;
    /// rides and calls from their moves, above).
    /// </summary>
    public override BoardSounds Sounds(BoardSounds sounds) => sounds
        .Common()
        .On<PhaseStartedEvent>(VanguardSfx.PhaseChange, started => started.Phase is VanguardAttackPhase or EndPhase)
        .On<AttackRequest>(VanguardSfx.Target)
        .On<SkillUseStartedEvent>(VanguardSfx.SkillActivated, where: started => started.Run.PlayArea)
        // A power up, not a guard's shield or a boost (the battle shows those)
        .On<StatChangedEvent<int>>(VanguardSfx.PowerUp, changed => changed.Which.IsSame(VanguardStats.Power)
            && changed.New > changed.Old && changed.Cause is not (GuardShieldRequest or BoostRequest))
        .On<StatChangedEvent<int>>(VanguardSfx.CriticalUp, changed => changed.Which.IsSame(VanguardStats.Critical) && changed.New > changed.Old);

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
}

public static class VanguardSfx
{
    public static readonly SfxCue Ride = new(nameof(Ride));
    public static readonly SfxCue Call = new(nameof(Call));
    public static readonly SfxCue Target = new(nameof(Target));
    public static readonly SfxCue PhaseChange = new(nameof(PhaseChange));
    public static readonly SfxCue PhaseChangeButton = new(nameof(PhaseChangeButton));
    public static readonly SfxCue PowerUp = new(nameof(PowerUp));
    public static readonly SfxCue CriticalUp = new(nameof(CriticalUp));
    public static readonly SfxCue SkillActivated = new(nameof(SkillActivated));
}
