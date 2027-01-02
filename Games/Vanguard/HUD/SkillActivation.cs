using System;
using System.Threading.Tasks;
using ArC.CardGames.Skills;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Shows which card's skill is being used, with the skill's sound: the card turns the effect's colour (%Glow) while two frames
/// come out of it, like a nudge: a thin one fast (%InnerFrame), then a thick one further and slower (%OuterFrame). A card the
/// board doesn't show (in the soul) only sounds. Over the board; hidden unless it plays, and laid on the card's own
/// place, so its scene is as large as a Card.
/// </summary>
public partial class SkillActivation : Control, IBindable<VanguardGameSession>
{
    /// <summary>How much of the glow's colour covers the card at its strongest.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")] public float GlowStrength { get; set; } = 0.65f;

    /// <summary>How far outside the card each frame ends, as a ratio of the card's width; both start at the card's edge.</summary>
    [ExportGroup("Distances")]
    [Export(PropertyHint.Range, "0,1,0.01")] public float InnerDistance { get; set; } = 0.12f;
    [Export(PropertyHint.Range, "0,1,0.01")] public float OuterDistance { get; set; } = 0.28f;

    /// <summary>Seconds each part takes.</summary>
    [ExportGroup("Times")]
    [Export(PropertyHint.Range, "0.01,2,0.01")] public float GlowInTime { get; set; } = 0.08f;
    [Export(PropertyHint.Range, "0.01,2,0.01")] public float GlowOutTime { get; set; } = 0.5f;
    [Export(PropertyHint.Range, "0.01,2,0.01")] public float InnerTime { get; set; } = 0.22f;
    /// <summary>Seconds the outer frame waits after the inner one set off.</summary>
    [Export(PropertyHint.Range, "0,2,0.01")] public float OuterDelay { get; set; } = 0.12f;
    [Export(PropertyHint.Range, "0.01,2,0.01")] public float OuterTime { get; set; } = 0.5f;

    IDisposable? subscription;

    private ColorRect Glow => GetNode<ColorRect>($"%{nameof(Glow)}");
    private NinePatchRect InnerFrame => GetNode<NinePatchRect>($"%{nameof(InnerFrame)}");
    private NinePatchRect OuterFrame => GetNode<NinePatchRect>($"%{nameof(OuterFrame)}");

    public override void _Ready() => Hide();

    public void Bind(VanguardGameSession session)
    {
        subscription?.Dispose();
        var driver = this.DependOn<ArcDriver>();
        subscription = session.EventBus.Subscribe<SkillUseStartedEvent>(started =>
        {
            var (card, from) = (started.Run.Activation.Card, started.Run.Activation.From);
            var side = driver.SideOf(started.Run.PlayArea);
            var context = driver.ContextFor(side);
            var view = driver.Shows(from) ? driver.ViewOf(from) : null;
            context.Present(async () =>
            {
                context.PlaySfx(VanguardSfx.SkillActivated);
                if(view is null || !Presenter.Animates(side)) return;
                await Play(view.FindCardNode(card)?.GetGlobalTransform() ?? view.GetCardTransform(card));
            });
        });
    }

    /// <summary>Plays once over the card at <paramref name="card"/> (global).</summary>
    public async Task Play(Transform2D card)
    {
        var place = GetParent<CanvasItem>().GetGlobalTransform().AffineInverse() * card;
        (Position, Rotation, Scale) = (place.Origin, place.Rotation, place.Scale);

        var (glow, inner, outer) = (Glow, InnerFrame, OuterFrame);
        foreach(var part in new CanvasItem[] { glow, inner, outer }) part.Modulate = Colors.Transparent;
        Show();

        var tween = CreateTween().SetParallel();
        tween.TweenProperty(glow, "modulate", Colors.White with { A = GlowStrength }, GlowInTime);
        tween.TweenProperty(glow, "modulate", Colors.Transparent, GlowOutTime).SetDelay(GlowInTime);
        ComeOut(tween, inner, InnerDistance, InnerTime, 0);
        ComeOut(tween, outer, OuterDistance, OuterTime, OuterDelay);
        try
        {
            await this.Play(tween);
        }
        finally
        {
            if(IsInstanceValid(this)) Hide();
        }
    }

    // Seen at once, it slows down as it gets there, fading over the second half
    private void ComeOut(Tween tween, NinePatchRect frame, float distance, float time, float delay)
    {
        tween.TweenMethod(Callable.From<float>(away => Surround(frame, away)), 0f, distance, time).SetDelay(delay)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(() => frame.Modulate = Colors.White)).SetDelay(delay);
        tween.TweenProperty(frame, "modulate", Colors.Transparent, time / 2).SetDelay(delay + time / 2);
    }

    // The same distance on every side; the frame's own scale is only how thick it's drawn
    private void Surround(NinePatchRect frame, float distance)
    {
        var by = Vector2.One * distance * Size.X;
        frame.Position = -by;
        frame.Size = (Size + by * 2) / frame.Scale;
    }

    public override void _ExitTree() => subscription?.Dispose();
}
