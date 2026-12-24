using System.Collections.Generic;
using GdUnit4;
using static ComponentTestBase;

/// <summary>Each game plays with the shared timings and sounds plus its own, never with those of the game played before it.</summary>
[TestSuite]
public sealed class PresentationConfigTests
{
    static readonly CardMove OwnMove = new("Test move");

    sealed class LoudGame : GamePresentation
    {
        public override IReadOnlyDictionary<CardMove, Transition> Moves { get; } = new Dictionary<CardMove, Transition>
        {
            [CardMoves.DeckToHand] = new(9),
            [OwnMove] = new(9),
        };
        public override IReadOnlyDictionary<SfxCue, string> SfxStreams { get; } = new Dictionary<SfxCue, string> { [CommonSfx.Draw] = "res://loud.ogg" };
        public override IReadOnlyDictionary<SfxCue, float> SfxBalance { get; } = new Dictionary<SfxCue, float> { [CommonSfx.Draw] = 2 };
        public override IReadOnlyDictionary<SfxCue, SfxSpacing> SfxSpacings { get; } = new Dictionary<SfxCue, SfxSpacing> { [CommonSfx.Shuffle] = new(9) };
    }

    [TestCase]
    public void AGameReplacesTheSharedSettings()
    {
        new LoudGame().Register();
        Same(9f, PresentationConfig.TimingOf(CardMoves.DeckToHand).Duration, "the game's own draw timing");
        Same("res://loud.ogg", PresentationConfig.SfxStreams[CommonSfx.Draw], "the game's own draw sound");
        Same(2f, AudioBalancer.RatioOf(CommonSfx.Draw), "the game's own draw volume");
        Same(CommonSfx.SfxStreams[CommonSfx.Shuffle], PresentationConfig.SfxStreams[CommonSfx.Shuffle], "the shared shuffle sound");
    }

    [TestCase]
    public void NextPhaseSoundsInVanguardOnly()
    {
        Same(VanguardSfx.PhaseChangeButton, new VanguardPresentation().ButtonSounds[BoardButton.NextPhase], "Vanguard's Next Phase sound");
        Same(0, new DefaultPresentation().ButtonSounds.Count, "button sounds of a game without its own");
    }

    [TestCase]
    public void TheNextGameStartsAfresh()
    {
        new DefaultPresentation().Register();
        var sharedDraw = PresentationConfig.TimingOf(CardMoves.DeckToHand);

        new LoudGame().Register();
        new DefaultPresentation().Register();
        Same(sharedDraw, PresentationConfig.TimingOf(CardMoves.DeckToHand), "the draw timing");
        Same(PresentationConfig.DefaultMove, PresentationConfig.TimingOf(OwnMove), "the other game's move");
        Same(CommonSfx.SfxStreams[CommonSfx.Draw], PresentationConfig.SfxStreams[CommonSfx.Draw], "the draw sound");
        Same(1f, AudioBalancer.RatioOf(CommonSfx.Draw), "the draw volume");
        Check(!PresentationConfig.SfxSpacings.ContainsKey(CommonSfx.Shuffle), "the other game's shuffle spacing is gone");
        Check(PresentationConfig.SfxSpacings.ContainsKey(CommonSfx.Draw), "the shared draw spacing is kept");
    }
}
