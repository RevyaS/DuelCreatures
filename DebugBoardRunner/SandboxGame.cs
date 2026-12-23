using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArC.CardGames.Components;

/// <summary>
/// A game in the animation sandbox: its presentation, and cards to play it with. Every move and every
/// <see cref="PoseFrames"/>/<see cref="Keyframes"/> of the presentation is listed by itself; only effects made of several
/// parts are written in <see cref="Effects"/>, one named like a move or keyframes replacing it.
/// </summary>
public sealed record SandboxGame(string Name, GamePresentation Presentation, Func<IReadOnlyList<CardBase>> Cards)
{
    const string MovesGroup = "Moves", KeyframesGroup = "Keyframes", SoundsGroup = "Sounds";
    public const string EffectsGroup = "Effects";

    /// <summary>Where each move goes from and to on the stage; one left out goes from the hand to the pile.</summary>
    public IReadOnlyDictionary<CardMove, (StageZone From, StageZone To)> Routes { get; init; } = new Dictionary<CardMove, (StageZone From, StageZone To)>();

    public IReadOnlyList<AnimationSample> Effects { get; init; } = [];

    static readonly Dictionary<CardMove, (StageZone From, StageZone To)> sharedRoutes = new()
    {
        [CardMoves.DeckToHand] = (StageZone.Deck, StageZone.Hand),
        [CardMoves.ToHand] = (StageZone.Zone, StageZone.Hand),
        [CardMoves.ToDeck] = (StageZone.Hand, StageZone.Deck),
    };

    public IReadOnlyList<AnimationSample> Samples()
    {
        var effects = Effects.Concat(SandboxGames.SharedEffects.Where(shared => Effects.All(own => own.Name != shared.Name))).ToList();
        var found = Moves().Concat(AllKeyframes()).Where(sample => effects.All(effect => effect.Name != sample.Name));
        return [.. effects, .. found, .. Sounds()];
    }

    private IEnumerable<AnimationSample> Moves() => StaticsOf<CardMove>(typeof(CardMoves)).Select(shared => shared.Value)
        .Concat(Presentation.Moves.Keys)
        .Distinct()
        .Select(move =>
        {
            var (from, to) = Routes.TryGetValue(move, out var own) ? own
                : sharedRoutes.TryGetValue(move, out var shared) ? shared
                : (StageZone.Hand, StageZone.Pile);
            return new AnimationSample(MovesGroup, move.Name, stage => stage.PlayMove(move, from, to));
        });

    private IEnumerable<AnimationSample> AllKeyframes()
    {
        var properties = Presentation.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach(var property in properties)
        {
            if(property.PropertyType == typeof(PoseFrames))
                yield return new(KeyframesGroup, property.Name, stage => stage.PlayPoses((PoseFrames)property.GetValue(Presentation)!));
            if(property.PropertyType == typeof(Keyframes))
                yield return new(KeyframesGroup, property.Name, stage => stage.PlayKeyframes((Keyframes)property.GetValue(Presentation)!));
        }
        foreach(var (name, keyframes) in StaticsOf<Keyframes>(typeof(PresentationConfig)))
            yield return new(KeyframesGroup, name, stage => stage.PlayKeyframes(keyframes));
    }

    private IEnumerable<AnimationSample> Sounds() => CommonSfx.SfxStreams.Keys.Concat(Presentation.SfxStreams.Keys)
        .Distinct()
        .Select(cue => new AnimationSample(SoundsGroup, cue.Name, stage => stage.PlaySound(cue)));

    private static IEnumerable<(string Name, T Value)> StaticsOf<T>(Type type) => type.GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.FieldType == typeof(T))
        .Select(field => (field.Name, (T)field.GetValue(null)!));
}
