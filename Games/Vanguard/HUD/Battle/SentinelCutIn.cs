using System.Threading.Tasks;
using Godot;

/// <summary>
/// A perfect guard's cut-in over the whole board: the sentinel's shield (%Icon) comes in from the guarding player's edge, spins
/// (around its upright axis) to the middle, grows facing the player, stays a moment and is gone at once. Its times add up to
/// about the length of its sound (VanguardSfx.Sentinel). Full size; hidden unless it plays.
/// </summary>
public partial class SentinelCutIn : Control
{
    /// <summary>The icon's width as it comes in, as a ratio of the screen's.</summary>
    [Export(PropertyHint.Range, "0.05,1,0.01")] public float IconWidth { get; set; } = 0.28f;
    /// <summary>How far from its edge of the screen it comes in to, as a ratio of the screen's height.</summary>
    [Export(PropertyHint.Range, "0,0.5,0.01")] public float ComesInTo { get; set; } = 0.25f;
    /// <summary>How many times it turns on its way to the middle; whole, so it ends facing the player.</summary>
    [Export(PropertyHint.Range, "0,10,1")] public int Turns { get; set; } = 3;
    /// <summary>How large it grows, as a ratio of the size it comes in with.</summary>
    [Export(PropertyHint.Range, "1,6,0.1")] public float GrowsTo { get; set; } = 3;

    /// <summary>Seconds each part takes.</summary>
    [ExportGroup("Times")]
    [Export(PropertyHint.Range, "0.05,3,0.05")] public float ComeInTime { get; set; } = 0.55f;
    [Export(PropertyHint.Range, "0.05,3,0.05")] public float SpinTime { get; set; } = 1.1f;
    [Export(PropertyHint.Range, "0.05,3,0.05")] public float GrowTime { get; set; } = 0.45f;
    [Export(PropertyHint.Range, "0,3,0.05")] public float HoldTime { get; set; } = 0.8f;

    private TextureRect Icon => GetNode<TextureRect>($"%{nameof(Icon)}");

    public override void _Ready() => Hide();

    /// <summary>Plays once: from the top when the opponent guards (<paramref name="opponents"/>), else from the bottom.</summary>
    public async Task Play(bool opponents)
    {
        var icon = Icon;
        var width = Size.X * IconWidth;
        icon.Size = new(width, width * icon.Texture.GetHeight() / icon.Texture.GetWidth());
        icon.PivotOffset = icon.Size / 2;
        icon.Scale = Vector2.One;
        icon.Position = new((Size.X - icon.Size.X) / 2, 0);
        // Where its centre is, from its edge of the screen
        void PlaceAt(float fromEdge) => icon.Position = icon.Position with { Y = (opponents ? fromEdge : Size.Y - fromEdge) - icon.Size.Y / 2 };
        PlaceAt(-icon.Size.Y / 2);
        Show();

        var tween = CreateTween();
        tween.TweenMethod(Callable.From<float>(PlaceAt), -icon.Size.Y / 2, Size.Y * ComesInTo, ComeInTime).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenMethod(Callable.From<float>(PlaceAt), Size.Y * ComesInTo, Size.Y / 2, SpinTime).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.Parallel().TweenMethod(Callable.From<float>(turned => icon.Scale = new(Mathf.Cos(turned), 1)), 0f, Turns * Mathf.Tau, SpinTime).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(icon, "scale", Vector2.One * GrowsTo, GrowTime).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenInterval(HoldTime);
        await this.Play(tween);
        Hide();
    }
}
