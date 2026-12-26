using System.Collections.Generic;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;

/// <summary>
/// One Piece's presentation (see GamePresentation): the Leader's stats beside its card, and how its moves look. A Character's
/// stats are on its card (CharacterStates). It has no sounds of its own yet: the shared draw and shuffle play.
/// </summary>
public sealed class OnePiecePresentation : GamePresentation
{
    const string DonBadge = "res://Games/OnePiece/Cards/DonBadge.tscn";

    public override IReadOnlyList<FieldStat> FieldStats { get; } =
    [
        FieldStat.Of(OnePieceStats.Power),
        // The DON!! given to it
        new FieldStat(card => card.Card is OnePieceUnitCard && card.Attached(OnePieceAttachments.Dons).Count is > 0 and var dons
            ? [ new StatReading.Badge(DonBadge, dons) ] : []).At(StatPlace.CenterRight),
    ];

    public override IReadOnlyDictionary<CardMove, Transition> Moves { get; } = new Dictionary<CardMove, Transition>
    {
        [OnePieceMoves.DonToArea]  = new(0.30f, Easing.EaseOut, Stagger: 0.08f),
        [OnePieceMoves.DeckToLife] = new(0.25f, Easing.EaseOut, Stagger: 0.05f),
        [OnePieceMoves.LifeToHand] = new(0.45f, Easing.EaseInOut),
        [OnePieceMoves.ToTrash]    = new(0.30f, Easing.EaseIn, Stagger: 0.04f),
    };

    public override MoveRules ShowMoves(MoveRules moves) => moves
        .Animate<IMoveReason, Deck, DonArea>(OnePieceMoves.DonToArea)
        .Animate<IMoveReason, Deck, Life>(OnePieceMoves.DeckToLife)
        .Animate<IMoveReason, Life, Hand>(OnePieceMoves.LifeToHand)
        .Animate<IMoveReason, ICardSpace, Trash>(OnePieceMoves.ToTrash);
}

// One Piece's own card movements (the shared ones are in CardMoves)
public static class OnePieceMoves
{
    public static readonly CardMove DonToArea = new(nameof(DonToArea));
    public static readonly CardMove DeckToLife = new(nameof(DeckToLife));
    public static readonly CardMove LifeToHand = new(nameof(LifeToHand));
    public static readonly CardMove ToTrash = new(nameof(ToTrash));
}
