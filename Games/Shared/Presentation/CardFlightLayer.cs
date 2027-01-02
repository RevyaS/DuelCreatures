using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

// Overlay above the board where card copies fly between zones, so the zones' own
// containers never see the in-between positions. All timings come from PresentationConfig, in SteadyTime.
public partial class CardFlightLayer : Control
{
    const string CardScenePath = "res://Games/Shared/Cards/Card.tscn";

    // Flies a copy of `card` from `from` to wherever `to` says (re-read every frame, so it
    // follows a destination that's still moving, e.g. a hand re-spacing its cards); along `path` when the move has one.
    // `hides` (the card's own nodes) are hidden until it's over, even when it fails
    public async Task Fly(CardBase card, Transform2D from, Func<Transform2D> to, Transition transition,
        bool faceUp, SleeveInfo? sleeve, IReadOnlyList<Card?> hides, Func<Card, Task>? path = null)
    {
        using var standIn = new StandIn(this, card, from, faceUp, sleeve, hides);
        var copy = standIn.Copy;
        if(path is not null)
        {
            await path(copy);
            return;
        }

        var tween = CreateTween();
        if(transition.Delay > 0)
        {
            tween.TweenInterval(transition.Delay);
        }
        tween.TweenMethod(Callable.From<float>(weight => Place(copy, from.InterpolateWith(to(), weight))),
                0f, 1f, Duration(transition.Duration))
            .SetTrans(transition.Ease.ToTransitionType())
            .SetEase(transition.Ease.ToEaseType());

        await this.Play(tween);
    }

    // Turns a card over in place; the face swaps at the keyframe where ScaleX reaches 0
    public async Task Flip(Card card, bool faceUp)
    {
        var frames = PresentationConfig.Flip.Frames;
        await PlayKeyframes(card, PresentationConfig.Flip, frameIndex =>
        {
            if(frames[frameIndex].ScaleX == 0)
            {
                card.IsFront = faceUp;
            }
        });

        if(IsInstanceValid(card))
        {
            card.IsFront = faceUp;
        }
    }

    // A few card backs ruffle above the deck and settle back
    public async Task Shuffle(Transform2D deck, SleeveInfo? sleeve, int cards = 3)
    {
        var shuffle = PresentationConfig.Shuffle;
        List<Task> animations = [];
        for(int i = 0; i < cards; i++)
        {
            var copy = CreateCopy(ResourceLoader.Load<PackedScene>(CardScenePath).Instantiate<Card>(), false, sleeve);
            Place(copy, deck);

            // Every other card moves the opposite way
            var keyframes = i % 2 == 0 ? shuffle : Mirror(shuffle);
            animations.Add(PlayAndFree(copy, keyframes, i * shuffle.Timing.Stagger));
        }
        await Task.WhenAll(animations);
    }

    // Plays `@keyframes`-style frames on `target`, relative to its current transform.
    // `onFrame` runs as each frame (by index) is reached.
    public async Task PlayKeyframes(Control target, Keyframes keyframes, Action<int>? onFrame = null, float delay = 0)
    {
        var frames = keyframes.Frames;
        if(frames.Length < 2) return;

        var timing = keyframes.Timing;
        var basePosition = target.Position;
        var baseRotation = target.Rotation;
        var baseScale = target.Scale;

        // Owned by this layer (not the target) so it still finishes if the target is freed
        var tween = CreateTween();
        if(delay + timing.Delay > 0)
        {
            tween.TweenInterval(delay + timing.Delay);
        }

        for(int i = 1; i < frames.Length; i++)
        {
            var frame = frames[i];
            var segment = Duration((frame.At - frames[i - 1].At) * timing.Duration);

            tween.TweenProperty(target, "position", basePosition + frame.Offset, segment)
                .SetTrans(timing.Ease.ToTransitionType()).SetEase(timing.Ease.ToEaseType());
            tween.Parallel().TweenProperty(target, "rotation", baseRotation + Mathf.DegToRad(frame.RotationDeg), segment)
                .SetTrans(timing.Ease.ToTransitionType()).SetEase(timing.Ease.ToEaseType());
            tween.Parallel().TweenProperty(target, "scale", new Vector2(baseScale.X * frame.Scale * frame.ScaleX, baseScale.Y * frame.Scale), segment)
                .SetTrans(timing.Ease.ToTransitionType()).SetEase(timing.Ease.ToEaseType());

            if(onFrame is not null)
            {
                var frameIndex = i;
                tween.TweenCallback(Callable.From(() => onFrame(frameIndex)));
            }
        }

        await this.Play(tween);
    }

    // Runs `apply` with a weight going 0 -> 1 over the transition (e.g. counting a number up)
    public async Task Animate(Transition transition, Action<float> apply)
    {
        var tween = CreateTween();
        if(transition.Delay > 0)
        {
            tween.TweenInterval(transition.Delay);
        }
        tween.TweenMethod(Callable.From(apply), 0f, 1f, Duration(transition.Duration))
            .SetTrans(transition.Ease.ToTransitionType())
            .SetEase(transition.Ease.ToEaseType());

        await this.Play(tween);
    }

    /// <summary>A copy of <paramref name="card"/> shown at <paramref name="at"/> (global) above the board; the caller frees it.</summary>
    public Card CreateCopy(CardBase card, Transform2D at, bool faceUp, SleeveInfo? sleeve)
    {
        var copy = CreateCopy(CardScenes.Create(card), faceUp, sleeve);
        Place(copy, at);
        return copy;
    }

    /// <summary>The copy of <paramref name="card"/> shown above the board now, the topmost of several; null when there's none.</summary>
    public Card? FindCopyOf(CardBase card) => GetChildren().OfType<Card>()
        .LastOrDefault(copy => !copy.IsQueuedForDeletion() && copy.CurrentCard is { } shown && shown.IsSame(card));

    /// <summary>Shows <paramref name="copy"/> in <paramref name="pose"/> about <paramref name="rest"/> (global).</summary>
    public void Pose(Control copy, Transform2D rest, CardPose pose) => Place(copy, Posed(rest, pose));

    /// <summary>The global transform of a card resting at <paramref name="rest"/> once in <paramref name="pose"/> (about its centre).</summary>
    public static Transform2D Posed(Transform2D rest, CardPose pose)
    {
        var size = SizeConstants.CardDefaultSize;
        var center = size / 2;
        var shape = new Transform2D(Mathf.DegToRad(pose.RotationDeg), new Vector2(pose.Scale * pose.Width, pose.Scale * pose.Upright), 0, Vector2.Zero);
        var local = new Transform2D(0, center) * shape * new Transform2D(0, -center);
        var lift = pose.Lift * rest.Y.Length() * size.Y;
        return new Transform2D(0, lift) * rest * local;
    }

    /// <summary>
    /// Takes <paramref name="copy"/> through <paramref name="frames"/> about <paramref name="rest"/> (re-read every frame);
    /// <paramref name="onFrame"/> runs as each pose (by index) is reached.
    /// </summary>
    public async Task PlayPoses(Control copy, Func<Transform2D> rest, PoseFrames frames, Action<int>? onFrame = null)
    {
        var poses = frames.Poses;
        if(poses.Length == 0) return;
        Pose(copy, rest(), poses[0]);
        if(poses.Length < 2) return;

        var timing = frames.Timing;
        var tween = CreateTween();
        if(timing.Delay > 0) tween.TweenInterval(timing.Delay);
        for(int i = 1; i < poses.Length; i++)
        {
            var (from, to) = (poses[i - 1], poses[i]);
            tween.TweenMethod(Callable.From<float>(weight =>
                {
                    if(IsInstanceValid(copy)) Pose(copy, rest(), CardPose.Lerp(from, to, weight));
                }), 0f, 1f, Duration((to.At - from.At) * timing.Duration))
                .SetTrans(timing.Ease.ToTransitionType())
                .SetEase(timing.Ease.ToEaseType());
            if(onFrame is not null)
            {
                var frameIndex = i;
                tween.TweenCallback(Callable.From(() => onFrame(frameIndex)));
            }
        }
        await this.Play(tween);
    }

    /// <summary>
    /// Moves <paramref name="copy"/> from <paramref name="from"/> to <paramref name="to"/> (global, re-read every frame) over
    /// <paramref name="transition"/>, shaped on the way by <paramref name="pose"/> (of the eased weight, 0 to 1), if given.
    /// </summary>
    public Task Travel(Control copy, Transform2D from, Func<Transform2D> to, Transition transition, Func<float, CardPose>? pose = null)
        => Animate(transition, weight =>
        {
            if(!IsInstanceValid(copy)) return;
            var at = from.InterpolateWith(to(), weight);
            Place(copy, pose is null ? at : Posed(at, pose(weight)));
        });

    /// <summary>Where a card just below one at <paramref name="card"/> (global) lies, turned like it, <paramref name="gap"/> of its height apart.</summary>
    public static Transform2D Below(Transform2D card, float gap) => card.TranslatedLocal(new(0, SizeConstants.CardDefaultSize.Y * (1 + gap)));

    /// <summary>
    /// Slides <paramref name="copy"/> from <see cref="Below"/> the card at <paramref name="card"/> (global, re-read every frame)
    /// in under it, until it's wholly covered. This layer is above the board, so what would be under the card is cut off at its
    /// bottom edge instead; the card has to lie straight or a quarter turn round.
    /// </summary>
    public async Task SlideUnder(Control copy, Func<Transform2D> card, float gap, Transition transition)
    {
        var size = SizeConstants.CardDefaultSize;
        // From the card's bottom edge down, in the card's own space
        var opening = new Control { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore, Size = new(size.X, size.Y * (1 + gap)) };
        AddChild(opening);
        try
        {
            Place(opening, Below(card(), 0));
            copy.Reparent(opening, keepGlobalTransform: false);
            copy.Rotation = 0;
            copy.Scale = Vector2.One;
            copy.Position = new(0, size.Y * gap);
            await Animate(transition, weight =>
            {
                if(!IsInstanceValid(copy)) return;
                Place(opening, Below(card(), 0));
                copy.Position = new(0, size.Y * Mathf.Lerp(gap, -1, weight));
            });
        }
        finally
        {
            // With the copy in it
            opening.QueueFree();
        }
    }

    public Task Wait(float seconds) => SteadyTime.Wait(this, seconds);

    private async Task PlayAndFree(Card copy, Keyframes keyframes, float delay)
    {
        await PlayKeyframes(copy, keyframes, delay: delay);
        copy.QueueFree();
    }

    private Card CreateCopy(Card copy, bool faceUp, SleeveInfo? sleeve)
    {
        AddChild(copy);
        copy.MouseFilter = MouseFilterEnum.Ignore;
        copy.SetAnchorsPreset(LayoutPreset.TopLeft);
        copy.PivotOffset = Vector2.Zero;
        copy.IsFront = faceUp;
        if(sleeve is not null)
        {
            copy.SleeveInfo = sleeve;
        }
        return copy;
    }

    // Transforms are global; this layer may not sit at the origin
    private void Place(Control copy, Transform2D globalTransform)
    {
        var local = GetGlobalTransform().AffineInverse() * globalTransform;
        copy.Position = local.Origin;
        copy.Rotation = local.Rotation;
        copy.Scale = local.Scale;
    }

    private static Keyframes Mirror(Keyframes keyframes)
    {
        var frames = Array.ConvertAll(keyframes.Frames, frame =>
            frame with { Offset = new Vector2(-frame.Offset.X, frame.Offset.Y), RotationDeg = -frame.RotationDeg });
        return keyframes with { Frames = frames };
    }

    private static float Duration(float seconds) => Mathf.Max(seconds, 0.001f);
}
