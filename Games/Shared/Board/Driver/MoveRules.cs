using System;
using System.Collections.Generic;
using ArC.CardGames.Components;
using Orientation = ArC.CardGames.Components.Orientation;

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
    readonly Dictionary<Orientation, (float Seconds, BoardSide Sides)> turnHolds = [];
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
    /// Holds the board once cards moved for <typeparamref name="TReason"/> by one of <paramref name="sides"/> have arrived, so
    /// they can be read (e.g. a drive check). Not an animation: it holds even when animations are off.
    /// </summary>
    public MoveRules Hold<TReason>(float seconds, BoardSide sides = BoardSide.Both) where TReason : IMoveReason
    {
        holds[typeof(TReason)] = (seconds, sides);
        return this;
    }

    /// <summary>
    /// Holds the board once a card on one of <paramref name="sides"/> turned to <paramref name="orientation"/>, so it can be
    /// seen before it moves on (e.g. a reversed character about to leave the stage).
    /// </summary>
    public MoveRules HoldTurned(Orientation orientation, float seconds, BoardSide sides = BoardSide.Both)
    {
        turnHolds[orientation] = (seconds, sides);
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
    /// The animation of moves for <typeparamref name="TReason"/> between these zones (<see cref="ICardSpace"/> means any): for
    /// a reason that moves cards to or from several places. Checked before <see cref="Animate{TReason}"/>, in the order
    /// registered.
    /// </summary>
    public MoveRules Animate<TReason, TFrom, TTo>(CardMove move) where TReason : IMoveReason where TFrom : ICardSpace where TTo : ICardSpace
    {
        animationsBetween.Add((typeof(TReason), typeof(TFrom), typeof(TTo), move));
        return this;
    }

    public CardMove MoveFor(IMoveReason reason, ICardSpace from, ICardSpace to)
    {
        // A card going from the deck to a hand is drawn, whatever the reason it moved
        if(from is Deck && to is Hand) return CardMoves.DeckToHand;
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
    /// The sound of cards moved for <typeparamref name="TReason"/> between these zones, once arrived: for a reason that makes
    /// several moves (a ride: the new vanguard sounds, the old one into the soul doesn't). Checked before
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

    /// <summary>How long the board holds once a card on <paramref name="side"/> turned to <paramref name="orientation"/>; zero when it doesn't.</summary>
    public float HoldForTurn(Orientation orientation, BoardSide side)
        => turnHolds.TryGetValue(orientation, out var hold) && hold.Sides.Includes(side) ? hold.Seconds : 0;
}
