using Godot;

/// <summary>
/// An unopened pack: the set's art, or its name on a plain pack while it has none. It's shown in two parts that meet at
/// <see cref="CutAt"/>, so it can be cut open there. The designed size is the scene's.
/// </summary>
public partial class PackView : Control
{
    const string ScenePath = "res://Screens/Gacha/PackView.tscn";

    /// <summary>Where the pack is cut, as a part of its height.</summary>
    [Export(PropertyHint.Range, "0.02, 0.5, 0.01")] public float CutAt { get; set; } = 0.12f;
    [Export] public float CutLineHeight { get; set; } = 10;
    /// <summary>How far the cut-off top flies, and the rest falls, as a part of the pack's height.</summary>
    [Export] public float TopFlight { get; set; } = 0.5f;
    [Export] public float RestFall { get; set; } = 0.9f;

    Control top = null!, rest = null!;
    ColorRect cutLine = null!;

    public static PackView Create(Texture2D? art, string setName, Color plainColor)
    {
        var pack = GD.Load<PackedScene>(ScenePath).Instantiate<PackView>();
        foreach(var face in new[] { "%TopFace", "%RestFace" })
        {
            var node = pack.GetNode<Control>(face);
            node.GetNode<TextureRect>("Art").Texture = art;
            var plain = node.GetNode<Control>("Plain");
            plain.Visible = art is null;
            plain.SelfModulate = plainColor;
            node.GetNode<Label>("Plain/SetName").Text = setName;
        }
        return pack;
    }

    public override void _Ready()
    {
        top = GetNode<Control>("%Top");
        rest = GetNode<Control>("%Rest");
        cutLine = GetNode<ColorRect>("%CutLine");
        PivotOffset = Size / 2;

        float cut = Size.Y * CutAt;
        (top.Position, top.Size) = (Vector2.Zero, new(Size.X, cut));
        (rest.Position, rest.Size) = (new(0, cut), new(Size.X, Size.Y - cut));
        foreach(var (face, y) in new[] { ("%TopFace", 0f), ("%RestFace", -cut) })
        {
            var node = GetNode<Control>(face);
            (node.Position, node.Size) = (new(0, y), Size);
        }
        (cutLine.Position, cutLine.Size) = (new(0, cut - CutLineHeight / 2), new(0, CutLineHeight));
    }

    /// <summary>Adds a line of light running across the cut to <paramref name="tween"/>.</summary>
    public void Cut(Tween tween, Transition timing)
        => tween.TweenProperty(cutLine, "size:x", Size.X, timing.Duration).SetTrans(timing.Ease.ToTransitionType()).SetEase(timing.Ease.ToEaseType());

    /// <summary>Adds the two parts coming away from each other to <paramref name="tween"/>, which plays its parts together.</summary>
    public void FallApart(Tween tween, Transition timing)
    {
        tween.TweenProperty(cutLine, "modulate:a", 0f, timing.Duration / 2);
        // The top is thrown up fast, the rest drops away like something let go of
        tween.TweenProperty(top, "position:y", top.Position.Y - Size.Y * TopFlight, timing.Duration).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(top, "modulate:a", 0f, timing.Duration);
        tween.TweenProperty(rest, "position:y", rest.Position.Y + Size.Y * RestFall, timing.Duration).SetTrans(timing.Ease.ToTransitionType()).SetEase(timing.Ease.ToEaseType());
        tween.TweenProperty(rest, "modulate:a", 0f, timing.Duration).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
    }
}
