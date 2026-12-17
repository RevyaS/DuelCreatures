using System.Collections.Generic;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>
/// YuGiOh's presentation: activations (a card lies back, rises with the activation sound, then goes on: <see cref="Lying"/>,
/// <see cref="Rise"/>), cards activated from the hand shown to both players first, and Xyz Summons (the monster waits above
/// its zone while its materials gather, then lands). See YuGiOhActivations, which plays them.
/// </summary>
public sealed class YuGiOhPresentation : GamePresentation
{
    /// <summary>How an activated card lies back before it rises.</summary>
    public CardPose Lying { get; init; } = new(Scale: 1.05f, Upright: 0.7f);

    /// <summary>How long an activated card on the field takes to lie back (<see cref="Lying"/>).</summary>
    public Transition LieBack { get; init; } = new(0.15f, Easing.EaseOut);

    /// <summary>
    /// An activated card rising (the activation sound plays as it starts), then lying back down and resting: from
    /// <see cref="Lying"/> to the rest. A card on the field, and a spell played from the hand once over its zone.
    /// </summary>
    public PoseFrames Rise { get; init; } = new(new(0.9f, Easing.EaseInOut),
        new(0.0f, Scale: 1.05f, Upright: 0.7f),
        new(0.4f, Lift: new(0, -0.25f), Scale: 1.3f, Upright: 0.95f),
        new(0.7f, Lift: new(0, -0.25f), Scale: 1.3f, Upright: 0.95f),
        new(0.85f, Scale: 1.05f, Upright: 0.7f),
        new(1.0f));

    /// <summary>
    /// A card activated from the hand (not played onto a zone, e.g. a monster's effect discarding it) rising where it's shown
    /// (<see cref="RevealScale"/>), from <see cref="Lying"/>; it stays in its last pose until it goes where the game sends it.
    /// </summary>
    public PoseFrames RiseFromHand { get; init; } = new(new(0.6f, Easing.EaseInOut),
        new(0.0f, Scale: 1.05f, Upright: 0.7f),
        new(0.6f, Lift: new(0, -0.2f), Scale: 1.25f, Upright: 0.95f),
        new(1.0f, Lift: new(0, -0.2f), Scale: 1.25f, Upright: 0.95f));

    /// <summary>A card activated from the hand going to where it's shown, turning face up on the way if it was hidden.</summary>
    public Transition RevealFromHand { get; init; } = new(0.35f, Easing.EaseOut);

    /// <summary>The size of a card activated from the hand where it's shown (the middle of its player's field), as a ratio of the Card component.</summary>
    public float RevealScale { get; init; } = 0.45f;

    /// <summary>How high above its zone an Xyz monster waits for its materials, in its own heights.</summary>
    public float XyzHoverHeight { get; init; } = 0.6f;

    /// <summary>How big an Xyz monster is while it waits above its zone.</summary>
    public float XyzHoverScale { get; init; } = 1.15f;

    /// <summary>The materials going to the Xyz monster's zone, under it.</summary>
    public Transition XyzGather { get; init; } = new(0.3f, Easing.EaseIn);

    /// <summary>The Xyz monster landing on its zone once its materials are there.</summary>
    public Transition XyzLand { get; init; } = new(0.12f, Easing.EaseIn);

    // transition: ...
    public override IReadOnlyDictionary<CardMove, Transition> Moves { get; } = new Dictionary<CardMove, Transition>
    {
        // To its place over the zone, turning face up (then it rises: Rise)
        [YuGiOhMoves.PlayFromHand] = new(0.35f, Easing.EaseOut),
        // From the Extra Deck up above its zone (then XyzGather, XyzLand)
        [YuGiOhMoves.XyzSummon] = new(0.35f, Easing.EaseOut),
    };

    // Sfx cue -> stream
    public override IReadOnlyDictionary<SfxCue, string> SfxStreams { get; } = new Dictionary<SfxCue, string>
    {
    };

    public override ArcDriver ShowMoves(ArcDriver driver) => driver
        // A spell played from the hand: shown activated on the way to its zone
        .Animate<PlayAbilityRequest, Hand, ICardSpace>(YuGiOhMoves.PlayFromHand)
        .Animate<XyzSummonRequest>(YuGiOhMoves.XyzSummon);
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
}
