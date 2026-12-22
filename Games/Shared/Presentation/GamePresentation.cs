using System.Collections.Generic;

/// <summary>
/// One game's presentation, in one place: how long its moves take (<see cref="Moves"/>), which sounds it has
/// (<see cref="SfxStreams"/>), how loud each plays (<see cref="SfxBalance"/>), how close together a burst of one may play
/// (<see cref="SfxSpacings"/>), which move reasons animate, sound and hold the board (<see cref="ShowMoves"/>) and which
/// events sound (<see cref="Sounds"/>). A game derives one (e.g. VanguardPresentation, WeissSchwarzPresentation) and
/// returns it from its BoardView's <c>Presentation</c>; the board registers it when it's ready and applies it when it
/// shows a game. The shared settings (who gets animations and sounds, flips, shuffles) stay in PresentationConfig.
/// </summary>
public abstract class GamePresentation
{
    /// <summary>The game's own moves and their timing (<c>transition: ...</c>); moves it leaves out use the shared ones.</summary>
    public virtual IReadOnlyDictionary<CardMove, Transition> Moves { get; } = new Dictionary<CardMove, Transition>();

    /// <summary>Sfx cue -> stream (res:// path). A shared cue listed here (CommonSfx.Draw) replaces the shared sound.</summary>
    public virtual IReadOnlyDictionary<SfxCue, string> SfxStreams { get; } = new Dictionary<SfxCue, string>();

    /// <summary>
    /// Sfx cue -> how loud it plays, as a ratio of its file's volume (0 silent, 1 as recorded, 2 twice as loud); cues left
    /// out play at 1.
    /// </summary>
    public virtual IReadOnlyDictionary<SfxCue, float> SfxBalance { get; } = new Dictionary<SfxCue, float>();

    /// <summary>Cues that come in bursts (draws, several power ups at once): how close together each may play.</summary>
    public virtual IReadOnlyDictionary<SfxCue, SfxSpacing> SfxSpacings { get; } = new Dictionary<SfxCue, SfxSpacing>();

    /// <summary>
    /// Which move reasons animate as which move, sound, or hold the board to be read (<c>moves.Animate</c>,
    /// <c>Sound</c>, <c>Hold</c>). Moves of reasons left out use <see cref="MoveRules"/>' defaults.
    /// </summary>
    public virtual MoveRules ShowMoves(MoveRules moves) => moves;

    /// <summary>Every sound the game's events play (see BoardSounds); the common ones (draws, shuffles) by default.</summary>
    public virtual BoardSounds Sounds(BoardSounds sounds) => sounds.Common();

    /// <summary>Makes the timings and sounds known to the shared presentation (the board does it once it's ready).</summary>
    public void Register()
    {
        PresentationConfig.Register(Moves, SfxStreams, SfxSpacings);
        AudioBalancer.Register(SfxBalance);
    }
}
