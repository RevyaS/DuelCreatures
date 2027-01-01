using System.Collections.Generic;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.WeissSchwarz;
using Orientation = ArC.CardGames.Components.Orientation;

/// <summary>
/// Weiss Schwarz's presentation (see GamePresentation): how its moves look, how long they take, what they hold for and
/// which sounds play. Change a timing in <see cref="Moves"/>, a volume in <see cref="SfxBalance"/>; a new sound is a cue
/// in <see cref="WeissSchwarzSfx"/>, its file in <see cref="SfxStreams"/>, and where it plays in <see cref="ShowMoves"/>
/// (a move's) or <see cref="Sounds"/> (an event's).
/// </summary>
public sealed class WeissSchwarzPresentation : GamePresentation
{
    /// <summary>How long a trigger check's card stays readable in the check zone, and for whose checks.</summary>
    public float TriggerRevealHold { get; init; } = 0.4f;
    public BoardSide TriggerReveal { get; init; } = BoardSide.Both;

    /// <summary>How long a character that lost its battle stays readable upside down: after the last battle it leaves at once.</summary>
    public float ReverseHold { get; init; } = 0.8f;

    const string LevelBadge = "res://Games/WeissSchwarz/Cards/LevelBadge.tscn";
    const string SoulIcon = "res://Assets/WeissSchwarz/Triggers/soul.png";

    public override IReadOnlyList<FieldStat> FieldStats { get; } =
    [
        // Above the footer, inside the box: what sticks out at the side is covered by the next box
        FieldStat.Badge(card => (card as WeissSchwarzCharacterCard)?.Level, LevelBadge).At(StatPlace.FooterTopLeft, overflow: new Godot.Vector2(0, 0.85f)),
        FieldStat.Of(WeissSchwarzStats.Power),
        // A picture for each soul, under the power (the footer's scene keeps room for them)
        FieldStat.Icons(WeissSchwarzStats.Soul, SoulIcon).At(StatPlace.FooterBottomLeft, overflow: new Godot.Vector2(0, 0.4f)),
    ];

    public override IReadOnlyDictionary<CardMove, Transition> Moves { get; } = new Dictionary<CardMove, Transition>
    {
        [WeissSchwarzMoves.DeckToCheckZone]       = new(0.30f, Easing.EaseOut),
        [WeissSchwarzMoves.DeckToDamage]          = new(0.25f, Easing.EaseOut),
        [WeissSchwarzMoves.DamageToClock]         = new(0.30f, Easing.EaseInOut, Stagger: 0.05f),
        [WeissSchwarzMoves.DamageCanceled]        = new(0.30f, Easing.EaseIn, Stagger: 0.05f),
        [WeissSchwarzMoves.Refresh]               = new(0.30f, Easing.EaseIn, Stagger: 0.02f),
        [WeissSchwarzMoves.ClockToLevel]          = new(0.40f, Easing.EaseInOut),
        [WeissSchwarzMoves.ToWaitingRoom]         = new(0.30f, Easing.EaseIn, Stagger: 0.04f),
    };

    // Sfx cue -> stream (none of its own yet: the shared draw and shuffle play)
    public override IReadOnlyDictionary<SfxCue, string> SfxStreams { get; } = new Dictionary<SfxCue, string>
    {
    };

    // Sfx cue -> how loud it plays, as a ratio of its file's volume (0 silent, 1 as recorded, 2 twice as loud)
    public override IReadOnlyDictionary<SfxCue, float> SfxBalance { get; } = new Dictionary<SfxCue, float>
    {
    };

    public override MoveRules ShowMoves(MoveRules moves) => moves
        // Damage: the cards revealed one by one, then together into the clock, or into the waiting room when canceled
        .Animate<IMoveReason, Deck, DamageResolution>(WeissSchwarzMoves.DeckToDamage)
        .Animate<IMoveReason, DamageResolution, Clock>(WeissSchwarzMoves.DamageToClock)
        .Animate<IMoveReason, DamageResolution, WaitingRoom>(WeissSchwarzMoves.DamageCanceled)
        // Level up: one card of the clock to the level, the rest to the waiting room
        .Animate<IMoveReason, Clock, Level>(WeissSchwarzMoves.ClockToLevel)
        .Animate<IMoveReason, Clock, WaitingRoom>(WeissSchwarzMoves.ToWaitingRoom)
        // Refresh: the waiting room back into the deck
        .Animate<PileEmptied, WaitingRoom, Deck>(WeissSchwarzMoves.Refresh)
        // Trigger check: the top card into the check zone, held to be read
        .Animate<CheckTopCardRequest, Deck, CheckZone>(WeissSchwarzMoves.DeckToCheckZone)
        .Hold<CheckTopCardRequest>(TriggerRevealHold, TriggerReveal)
        // A character losing its battle: seen reversed before the encore step takes it away
        .HoldTurned(Orientation.REVERSE, ReverseHold);
}

// Weiss Schwarz's own card movements (the shared ones are in CardMoves)
public static class WeissSchwarzMoves
{
    public static readonly CardMove DeckToCheckZone = new(nameof(DeckToCheckZone));
    public static readonly CardMove DeckToDamage = new(nameof(DeckToDamage));
    public static readonly CardMove DamageToClock = new(nameof(DamageToClock));
    public static readonly CardMove DamageCanceled = new(nameof(DamageCanceled));
    public static readonly CardMove Refresh = new(nameof(Refresh));
    public static readonly CardMove ClockToLevel = new(nameof(ClockToLevel));
    public static readonly CardMove ToWaitingRoom = new(nameof(ToWaitingRoom));
}

// Weiss Schwarz's own sounds (the shared ones are in CommonSfx): add a cue here and its file in SfxStreams
public static class WeissSchwarzSfx
{
}
