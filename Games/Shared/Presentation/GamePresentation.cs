using System.Collections.Generic;

/// <summary>
/// One game's presentation: its moves' timing, its sounds, and which moves and events use them. A game derives one and
/// returns it from its BoardView's <c>Presentation</c>. The shared settings (who gets animations and sounds, flips,
/// shuffles) stay in PresentationConfig.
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

    /// <summary>What the slot of a card in play shows (<see cref="CardStatsOverlay"/>): in its footer, left to right, or at a corner (FieldStat.At); none: cards keep their stats on them.</summary>
    public virtual IReadOnlyList<FieldStat> FieldStats { get; } = [];

    /// <summary>The sound of each HUD button as the player presses it; buttons left out are silent.</summary>
    public virtual IReadOnlyDictionary<BoardButton, SfxCue> ButtonSounds { get; } = new Dictionary<BoardButton, SfxCue>();

    /// <summary>The sound of a prompt's OK and Cancel, on every input screen; one left out is silent.</summary>
    public virtual IReadOnlyDictionary<PromptButton, SfxCue> PromptSounds { get; } = new Dictionary<PromptButton, SfxCue>();

    /// <summary>What plays as the game's result shows; null: nothing.</summary>
    public virtual SfxCue? SoundOfResult(bool playerWins) => null;

    /// <summary>
    /// Which move reasons animate as which move, sound, or hold the board to be read (<c>moves.Animate</c>,
    /// <c>Sound</c>, <c>Hold</c>). Moves of reasons left out use <see cref="MoveRules"/>' defaults.
    /// </summary>
    public virtual MoveRules ShowMoves(MoveRules moves) => moves;

    /// <summary>Every sound the game's events play (see BoardSounds); the common ones (draws, shuffles) by default.</summary>
    public virtual BoardSounds Sounds(BoardSounds sounds) => sounds.Common();

    /// <summary>Plays with these timings and sounds from now on, instead of the last game's (the board does it once it's ready).</summary>
    public void Register()
    {
        PresentationConfig.Use(this);
        AudioBalancer.Use(SfxBalance);
    }
}
