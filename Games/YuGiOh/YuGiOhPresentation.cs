using System.Collections.Generic;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Premade;
using ArC.CardGames.Rules;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// YuGiOh's presentation: activations (a card rises with the activation sound, then goes on: <see cref="Rise"/>), cards activated from the hand shown to both players first, and Xyz Summons (the monster waits above
/// its zone while its materials gather, then lands). See YuGiOhActivations, which plays them.
/// </summary>
public sealed class YuGiOhPresentation : GamePresentation
{
    /// <summary>
    /// An activated card rising (the activation sound plays as it starts), staying up a moment, then back down where it
    /// rests. A card on the field, and a spell played from the hand once over its zone.
    /// </summary>
    public PoseFrames Rise { get; init; } = new(new(0.8f, Easing.EaseInOut),
        new(0.0f),
        new(0.4f, Lift: new(0, -0.25f), Scale: 1.3f),
        new(0.75f, Lift: new(0, -0.25f), Scale: 1.3f),
        new(1.0f));

    /// <summary>
    /// A card activated from the hand (not played onto a zone, e.g. a monster's effect discarding it) rising where it's shown
    /// (<see cref="RevealScale"/>); it stays in its last pose until it goes where the game sends it.
    /// </summary>
    public PoseFrames RiseFromHand { get; init; } = new(new(0.7f, Easing.EaseInOut),
        new(0.0f),
        new(0.6f, Lift: new(0, -0.2f), Scale: 1.25f),
        new(1.0f, Lift: new(0, -0.2f), Scale: 1.25f));

    /// <summary>A card activated from the hand going to where it's shown, turning face up on the way if it was hidden.</summary>
    public Transition RevealFromHand { get; init; } = new(0.35f, Easing.EaseOut);

    /// <summary>The size of a card activated from the hand where it's shown (the middle of its player's field), as a ratio of the Card component.</summary>
    public float RevealScale { get; init; } = 0.45f;

    /// <summary>How high above its zone an Xyz monster waits for its materials, in its own heights.</summary>
    public float XyzHoverHeight { get; init; } = 0.6f;

    /// <summary>How big an Xyz monster is while it waits above its zone.</summary>
    public float XyzHoverScale { get; init; } = 1.15f;

    /// <summary>The materials going to the Xyz monster's zone, under it.</summary>
    public Transition XyzGather { get; init; } = new(0.5f, Easing.EaseIn);

    /// <summary>The Xyz monster landing on its zone once its materials are there.</summary>
    public Transition XyzLand { get; init; } = new(0.22f, Easing.EaseIn);

    /// <summary>The colour a negated card turns (its activation or its effect), for <see cref="NegatedHold"/> seconds.</summary>
    public Color NegatedColor { get; init; } = new(0.35f, 0.35f, 0.35f);
    /// <summary>How long a negated card stays greyed out, then it fades back (<see cref="NegatedFade"/>).</summary>
    public float NegatedHold { get; init; } = 0.5f;
    public Transition NegatedGreyOut { get; init; } = new(0.12f, Easing.EaseOut);
    public Transition NegatedFade { get; init; } = new(0.25f, Easing.EaseIn);

    public override IReadOnlyList<FieldStat> FieldStats { get; } =
    [
        FieldStat.Icon(YuGiOhIcons.AttributeOf).At(StatPlace.TopLeft),
        FieldStat.Icon(YuGiOhIcons.PropertyOf).At(StatPlace.TopRight),
        FieldStat.WithIcon(YuGiOhStats.Level, YuGiOhIcons.Level).At(StatPlace.TopRight),
        FieldStat.WithIcon(YuGiOhStats.Rank, YuGiOhIcons.Rank).At(StatPlace.TopRight),
        FieldStat.Of(YuGiOhStats.Attack),
        // A Link Monster has no DEF
        FieldStat.Of(YuGiOhStats.Defense).Where(card => card is not YuGiOhLinkMonsterCard),
        FieldStat.Of(YuGiOhStats.LinkRating, "LINK-").At(StatPlace.BottomRight, overflow: 0.5f),
    ];

    public override IReadOnlyDictionary<CardMove, Transition> Moves { get; } = new Dictionary<CardMove, Transition>
    {
        // To its place over the zone, turning face up (then it rises: Rise)
        [YuGiOhMoves.PlayFromHand] = new(0.45f, Easing.EaseOut),
        // From the Extra Deck up above its zone (then XyzGather, XyzLand)
        [YuGiOhMoves.XyzSummon] = new(0.55f, Easing.EaseOut),
    };

    private const string SfxPath = "res://Assets/YuGiOh/Sfx/";
    public override IReadOnlyDictionary<SfxCue, string> SfxStreams { get; } = new Dictionary<SfxCue, string>
    {
        [YuGiOhSfx.Activation] = SfxPath + "activation.ogg",
        [YuGiOhSfx.Negated] = SfxPath + "negated.ogg",
        [YuGiOhSfx.PlayerTurn] = SfxPath + "SE_NEXT_TURN_PLAYER.wav",
        [YuGiOhSfx.OpponentTurn] = SfxPath + "SE_NEXT_TURN_RIVAL.wav",
        // The files of the other phases sound the same
        [YuGiOhSfx.PlayerPhase] = SfxPath + "SE_PHASE_MAIN1.wav",
        [YuGiOhSfx.OpponentPhase] = SfxPath + "SE_PHASE_OPP_MAIN1.wav",
        [YuGiOhSfx.TributeSummon] = SfxPath + "SE_SUMMON_ADVANCE.wav",
        [YuGiOhSfx.Materials] = SfxPath + "SE_SUMMON_EYZ_MATERIAL.wav",
        [YuGiOhSfx.XyzSummon] = SfxPath + "SE_SMN_XYZ_04.wav",
        [YuGiOhSfx.SynchroSummon] = SfxPath + "SE_SMN_SYNCHRO_05.wav",
        [YuGiOhSfx.LinkSummon] = SfxPath + "SE_SMN_LINK_05.wav",
        [YuGiOhSfx.Decide] = SfxPath + "SE_MENU_DECIDE.wav",
        [YuGiOhSfx.Cancel] = SfxPath + "SE_MENU_CANCEL.wav",
    };

    public override IReadOnlyDictionary<SfxCue, float> SfxBalance { get; } = new Dictionary<SfxCue, float>
    {
        // Recorded much louder than the phases and prompts
        [YuGiOhSfx.Materials] = 0.6f,
        [YuGiOhSfx.XyzSummon] = 0.6f,
        [YuGiOhSfx.SynchroSummon] = 0.6f,
        [YuGiOhSfx.LinkSummon] = 0.6f,
    };

    public override IReadOnlyDictionary<PromptButton, SfxCue> PromptSounds { get; } = new Dictionary<PromptButton, SfxCue>
    {
        [PromptButton.Ok] = YuGiOhSfx.Decide,
        [PromptButton.Cancel] = YuGiOhSfx.Cancel,
    };

    /// <summary>
    /// The sounds of the game's events. An activation, a negation and an Xyz Summon's materials sound from their animations
    /// (<see cref="YuGiOhEffects"/>).
    /// </summary>
    public override BoardSounds Sounds(BoardSounds sounds) => sounds
        .Common()
        .On<TurnStartedEvent>(YuGiOhSfx.PlayerTurn, YuGiOhSfx.OpponentTurn, started => started.TurnPlayer)
        // Not the Draw Phase: the turn sounds as it starts
        .On<PhaseStartedEvent>(YuGiOhSfx.PlayerPhase, YuGiOhSfx.OpponentPhase, started => started.TurnPlayer,
            started => started.Phase is StandbyPhase or YuGiOhMainPhase or YuGiOhBattlePhase or YuGiOhEndPhase)
        .On<SynchroMaterialRequest>(YuGiOhSfx.Materials)
        .On<LinkMaterialRequest>(YuGiOhSfx.Materials)
        // Summons are raised once the monster is on its zone, so they sound as it lands
        .On<PlayUnitRequest>(YuGiOhSfx.TributeSummon, play => play is { Mechanic: NormalSummon, Card: YuGiOhNormalMonsterCard monster }
            && YuGiOhGameRules.TributesNeeded(monster) > 0)
        .On<PlayUnitRequest>(YuGiOhSfx.XyzSummon, play => play.Mechanic is XyzSummonMechanic)
        .On<PlayUnitRequest>(YuGiOhSfx.SynchroSummon, play => play.Mechanic is SynchroSummonMechanic)
        .On<PlayUnitRequest>(YuGiOhSfx.LinkSummon, play => play.Mechanic is LinkSummon);

    public override MoveRules ShowMoves(MoveRules moves) => moves
        // A spell played from the hand: shown activated on the way to its zone
        .Animate<PlayAbilityRequest, Hand, ICardSpace>(YuGiOhMoves.PlayFromHand)
        .Animate<PlayUnitRequest, ExtraDeck, MonsterZone>(YuGiOhMoves.XyzSummon);
}

public static class YuGiOhMoves
{
    public static readonly CardMove PlayFromHand = new(nameof(PlayFromHand));
    public static readonly CardMove XyzSummon = new(nameof(XyzSummon));
}

public static class YuGiOhSfx
{
    /// <summary>A card's effect is activated (as it rises).</summary>
    public static readonly SfxCue Activation = new(nameof(Activation));
    /// <summary>A card's activation or effect is negated (as it greys out).</summary>
    public static readonly SfxCue Negated = new(nameof(Negated));
    public static readonly SfxCue PlayerTurn = new(nameof(PlayerTurn));
    public static readonly SfxCue OpponentTurn = new(nameof(OpponentTurn));
    public static readonly SfxCue PlayerPhase = new(nameof(PlayerPhase));
    public static readonly SfxCue OpponentPhase = new(nameof(OpponentPhase));
    /// <summary>A monster Normal Summoned with Tributes lands on its zone.</summary>
    public static readonly SfxCue TributeSummon = new(nameof(TributeSummon));
    /// <summary>Materials are used: gathered under an Xyz Monster, or sent away for a Synchro or Link Monster.</summary>
    public static readonly SfxCue Materials = new(nameof(Materials));
    /// <summary>The Xyz Monster lands on its zone.</summary>
    public static readonly SfxCue XyzSummon = new(nameof(XyzSummon));
    public static readonly SfxCue SynchroSummon = new(nameof(SynchroSummon));
    public static readonly SfxCue LinkSummon = new(nameof(LinkSummon));
    /// <summary>A prompt's OK, and its Cancel.</summary>
    public static readonly SfxCue Decide = new(nameof(Decide));
    public static readonly SfxCue Cancel = new(nameof(Cancel));
}
