using System.Collections.Generic;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;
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
        FieldStat.Of(YuGiOhStats.Level, "★").At(StatPlace.TopRight),
        FieldStat.Of(YuGiOhStats.Rank, "☆").At(StatPlace.TopRight),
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
    };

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
}
