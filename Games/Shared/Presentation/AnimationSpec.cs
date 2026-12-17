using System;
using Godot;

// Which side(s) of the board a setting applies to
[Flags]
public enum BoardSide
{
    None = 0,
    Player = 1,
    Opponent = 2,
    Both = Player | Opponent,
}

// A card movement that can be animated, by name, so each game adds its own next to the shared
// ones (CardMoves). Its timing comes from PresentationConfig.TimingOf.
public readonly record struct CardMove(string Name);

// Movements every card game has
public static class CardMoves
{
    public static readonly CardMove DeckToHand = new(nameof(DeckToHand));
    // To the hand from anywhere but the deck
    public static readonly CardMove ToHand = new(nameof(ToHand));
    public static readonly CardMove ToDeck = new(nameof(ToDeck));
}

// CSS-like timing functions
public enum Easing
{
    Linear,
    EaseIn,
    EaseOut,
    EaseInOut,
    BackOut,
}

// Like `transition: <duration> <timing-function> <delay>`. Durations are in seconds.
// Stagger is the extra delay per card when several cards move together.
public record Transition(float Duration, Easing Ease = Easing.EaseOut, float Delay = 0, float Stagger = 0);

// Like one step of `@keyframes`: At goes from 0 (0%) to 1 (100%),
// the rest is relative to the target's resting transform (Scale is uniform, ScaleX horizontal only)
public record Keyframe(float At, Vector2 Offset = default, float RotationDeg = 0, float ScaleX = 1, float Scale = 1);

// Like `@keyframes name { ... }` plus the animation's timing
public record Keyframes(Transition Timing, params Keyframe[] Frames);

public static class BoardSideExtensions
{
    public static bool Includes(this BoardSide flags, BoardSide side)
    {
        return side != BoardSide.None && (flags & side) == side;
    }
}

public static class EasingExtensions
{
    public static Tween.TransitionType ToTransitionType(this Easing easing) => easing switch
    {
        Easing.Linear => Tween.TransitionType.Linear,
        Easing.BackOut => Tween.TransitionType.Back,
        _ => Tween.TransitionType.Cubic,
    };

    public static Tween.EaseType ToEaseType(this Easing easing) => easing switch
    {
        Easing.EaseIn => Tween.EaseType.In,
        Easing.EaseInOut => Tween.EaseType.InOut,
        _ => Tween.EaseType.Out,
    };
}

/// <summary>
/// One pose of a card relative to where it rests, about the card's centre. <paramref name="Lift"/> moves it on the screen, in
/// its own heights (negative Y is up); <paramref name="RotationDeg"/> turns it; <paramref name="Scale"/> grows it;
/// <paramref name="Width"/> narrows it (0: edge on, halfway through a turn over); <paramref name="Upright"/> shortens it
/// (1 standing, below 1 lying back as if on a table seen from in front). <paramref name="At"/> is where it is in its
/// <see cref="PoseFrames"/>, from 0 to 1.
/// </summary>
public record CardPose(float At = 0, Vector2 Lift = default, float RotationDeg = 0, float Scale = 1, float Width = 1, float Upright = 1)
{
    /// <summary>The card as it rests.</summary>
    public static readonly CardPose Rest = new();

    public static CardPose Lerp(CardPose from, CardPose to, float weight) => new(
        Mathf.Lerp(from.At, to.At, weight),
        from.Lift.Lerp(to.Lift, weight),
        Mathf.Lerp(from.RotationDeg, to.RotationDeg, weight),
        Mathf.Lerp(from.Scale, to.Scale, weight),
        Mathf.Lerp(from.Width, to.Width, weight),
        Mathf.Lerp(from.Upright, to.Upright, weight));
}

/// <summary>Like <c>@keyframes</c> of <see cref="CardPose"/>s: the card goes through them in order, over the timing.</summary>
public record PoseFrames(Transition Timing, params CardPose[] Poses)
{
    /// <summary>Its last pose: where it ends.</summary>
    public CardPose End => Poses.Length > 0 ? Poses[^1] : CardPose.Rest;
}
