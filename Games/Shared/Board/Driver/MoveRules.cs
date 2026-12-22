using System;
using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;

/// <summary>
/// How a game's moves look and sound, by their reason (and the zones they go between): the animation, the sound once the
/// cards have arrived, and how long the board then holds to be read. The game says it once (GamePresentation.ShowMoves);
/// ArcDriver asks for each move. Moves of reasons left out use the shared moves to the hand and the deck, or
/// <see cref="DefaultMove"/>.
/// </summary>
public sealed class MoveRules
{
    public static readonly CardMove DefaultMove = new(nameof(DefaultMove));

    readonly Dictionary<Type, CardMove> animations = [];
    readonly Dictionary<Type, SfxCue> sounds = [];
    readonly Dictionary<Type, (float Seconds, BoardSide Sides)> holds = [];
    readonly List<(Type Reason, Type From, Type To, CardMove Move)> animationsBetween = [];
    readonly List<(Type Reason, Type From, Type To, SfxCue Cue)> soundsBetween = [];

    /// <summary>
    /// Animates moves for <typeparamref name="TReason"/> (or a reason deriving from it) as <paramref name="move"/>, for
    /// its timing (PresentationConfig). The most specific registered reason type wins.
    /// </summary>
    public MoveRules Animate<TReason>(CardMove move) where TReason : IMoveReason
    {
        animations[typeof(TReason)] = move;
        return this;
    }

    /// <summary>
    /// Plays <paramref name="cue"/> when cards moved for <typeparamref name="TReason"/> (or a reason deriving from it)
    /// have arrived, e.g. a ride's sound once the new vanguard is on its circle. The most specific registered reason wins.
    /// </summary>
    public MoveRules Sound<TReason>(SfxCue cue) where TReason : IMoveReason
    {
        sounds[typeof(TReason)] = cue;
        return this;
    }

    /// <summary>
    /// Holds the board for <paramref name="seconds"/> once cards moved for <typeparamref name="TReason"/> have arrived,
    /// so they can be read before the game goes on (e.g. a drive check), when the side that moved them is one of
    /// <paramref name="sides"/> (e.g. only the opponent's guards: the player placed their own). Not an animation: it
    /// holds even when animations are off.
    /// </summary>
    public MoveRules Hold<TReason>(float seconds, BoardSide sides = BoardSide.Both) where TReason : IMoveReason
    {
        holds[typeof(TReason)] = (seconds, sides);
        return this;
    }

    // The reason's own type, then its base types, then its interfaces
    private static bool TryFind<T>(Dictionary<Type, T> byReason, IMoveReason reason, out T found)
    {
        for(var type = reason.GetType(); type is not null; type = type.BaseType)
        {
            if(byReason.TryGetValue(type, out found!)) return true;
        }
        foreach(var type in reason.GetType().GetInterfaces())
        {
            if(byReason.TryGetValue(type, out found!)) return true;
        }
        found = default!;
        return false;
    }

    /// <summary>
    /// Animates moves for <typeparamref name="TReason"/> from a <typeparamref name="TFrom"/> zone into a
    /// <typeparamref name="TTo"/> zone as <paramref name="move"/> (<see cref="ICardSpace"/> for either end means any zone):
    /// for a reason that moves cards to or from several places (a battle's guardians and hit units, a trigger check's card
    /// to the hand or the damage zone). Checked before <see cref="Animate{TReason}"/>, in the order registered.
    /// </summary>
    public MoveRules Animate<TReason, TFrom, TTo>(CardMove move) where TReason : IMoveReason where TFrom : ICardSpace where TTo : ICardSpace
    {
        animationsBetween.Add((typeof(TReason), typeof(TFrom), typeof(TTo), move));
        return this;
    }

    /// <summary>What a move for <paramref name="reason"/> between these zones is animated as.</summary>
    public CardMove MoveFor(IMoveReason reason, ICardSpace from, ICardSpace to)
    {
        foreach(var (reasonType, fromType, toType, between) in animationsBetween)
        {
            if(reasonType.IsInstanceOfType(reason) && fromType.IsInstanceOfType(from) && toType.IsInstanceOfType(to)) return between;
        }
        if(TryFind(animations, reason, out var move)) return move;
        return to switch
        {
            Hand => CardMoves.ToHand,
            Deck => CardMoves.ToDeck,
            _ => DefaultMove,
        };
    }

    /// <summary>
    /// Plays <paramref name="cue"/> when cards moved for <typeparamref name="TReason"/> from a <typeparamref name="TFrom"/>
    /// zone into a <typeparamref name="TTo"/> zone have arrived: for a reason that moves several cards in several moves
    /// (a ride: the new vanguard onto its circle, sounded; the old one into the soul, not). Checked before
    /// <see cref="Sound{TReason}"/>, in the order registered.
    /// </summary>
    public MoveRules Sound<TReason, TFrom, TTo>(SfxCue cue) where TReason : IMoveReason where TFrom : ICardSpace where TTo : ICardSpace
    {
        soundsBetween.Add((typeof(TReason), typeof(TFrom), typeof(TTo), cue));
        return this;
    }

    /// <summary>What plays once cards moved for <paramref name="reason"/> between these zones have arrived, if anything.</summary>
    public bool TrySoundFor(IMoveReason reason, ICardSpace from, ICardSpace to, out SfxCue cue)
    {
        foreach(var (reasonType, fromType, toType, between) in soundsBetween)
        {
            if(reasonType.IsInstanceOfType(reason) && fromType.IsInstanceOfType(from) && toType.IsInstanceOfType(to))
            {
                cue = between;
                return true;
            }
        }
        return TryFind(sounds, reason, out cue);
    }

    /// <summary>How long the board holds once cards <paramref name="mover"/> moved for <paramref name="reason"/> have arrived; zero when it doesn't.</summary>
    public float HoldFor(IMoveReason reason, BoardSide mover)
        => TryFind(holds, reason, out var hold) && hold.Sides.Includes(mover) ? hold.Seconds : 0;
}
