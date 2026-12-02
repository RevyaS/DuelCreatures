using System.Collections.Generic;

// Sounds every game has. Their streams default to the shared files (Assets/Shared/Sfx); a game may give its own
// (e.g. VanguardPresentationConfig.SfxStreams) and BoardSounds.Common plays them.
public static class CommonSfx
{
    public static readonly SfxCue Draw = new(nameof(Draw));
    public static readonly SfxCue Shuffle = new(nameof(Shuffle));

    private const string SfxPath = "res://Assets/Sfx/Shared/";
    // Sfx cue -> stream
    public static readonly Dictionary<SfxCue, string> SfxStreams = new()
    {
        [Draw] = SfxPath + "card_draw.ogg",
        [Shuffle] = SfxPath + "deck_shuffle.ogg",
    };

    // The opening hand comes in a burst
    public static readonly Dictionary<SfxCue, SfxSpacing> SfxSpacings = new()
    {
        [Draw] = new(Gap: 0.08f, MaxWaiting: 5),
    };

    // When any board starts, before the game's own (which may replace these streams)
    public static void Register() => PresentationConfig.Register(new Dictionary<CardMove, Transition>(), SfxStreams, SfxSpacings);
}
