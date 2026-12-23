using System.Collections.Generic;

// Presentation settings every game shares: who gets animations/Sfx, and the shared timings.
// Reads like CSS: Transition ~ `transition: <duration> <timing-function> <delay>`,
// Keyframes ~ `@keyframes`. The moves and sounds are the shared ones plus those of the game being shown (Use).
public static class PresentationConfig
{
    public static BoardSide Animations = BoardSide.Both;
    public static BoardSide Sfx = BoardSide.Both;

    static readonly Dictionary<CardMove, Transition> sharedMoves = new()
    {
        [CardMoves.DeckToHand] = new(0.35f, Easing.EaseOut, Stagger: 0.08f),
        [CardMoves.ToHand]     = new(0.35f, Easing.EaseInOut),
        [CardMoves.ToDeck]     = new(0.30f, Easing.EaseIn, Stagger: 0.06f),
    };

    // The shared moves' timings, with the shown game's own
    static readonly Dictionary<CardMove, Transition> moves = new(sharedMoves);

    // For a move no game gave a timing
    public static Transition DefaultMove = new(0.30f, Easing.EaseInOut);

    public static Transition TimingOf(CardMove move) => moves.TryGetValue(move, out var timing) ? timing : DefaultMove;

    // @keyframes flip (the face swaps at the frame where ScaleX is 0)
    public static readonly Keyframes Flip = new(new(0.25f, Easing.EaseInOut),
        new(0.0f),
        new(0.5f, ScaleX: 0f),
        new(1.0f));

    public static readonly Keyframes Shuffle = new(new(0.5f, Easing.EaseInOut, Stagger: 0.06f),
        new(0.0f),
        new(0.33f, Offset: new(-30, -20), RotationDeg: -8),
        new(0.66f, Offset: new(30, -20), RotationDeg: 8),
        new(1.0f));

    // A stat changing on a card (e.g. power): the number counts to the new value...
    public static readonly Transition StatChange = new(0.30f, Easing.EaseOut);

    // ...while its panel pulses (@keyframes pulse)
    public static readonly Keyframes StatChangePulse = new(new(0.30f, Easing.EaseOut),
        new(0.0f),
        new(0.4f, Scale: 1.25f),
        new(1.0f));

    // Sfx cue -> stream; games add theirs (cues without a stream are silent)
    public static readonly Dictionary<SfxCue, string> SfxStreams = new();

    // Sfx cue -> how close together it may play (cues without one play at once, every time)
    public static readonly Dictionary<SfxCue, SfxSpacing> SfxSpacings = new();

    /// <summary>
    /// The timings and sounds of <paramref name="game"/>, on top of the shared ones (which it may replace). Those of the game
    /// shown before are dropped.
    /// </summary>
    public static void Use(GamePresentation game)
    {
        Fill(moves, sharedMoves, game.Moves);
        Fill(SfxStreams, CommonSfx.SfxStreams, game.SfxStreams);
        Fill(SfxSpacings, CommonSfx.SfxSpacings, game.SfxSpacings);
    }

    private static void Fill<TKey, TValue>(Dictionary<TKey, TValue> used, IReadOnlyDictionary<TKey, TValue> shared, IReadOnlyDictionary<TKey, TValue> own)
        where TKey : notnull
    {
        used.Clear();
        foreach(var (key, value) in shared) used[key] = value;
        foreach(var (key, value) in own) used[key] = value;
    }
}
