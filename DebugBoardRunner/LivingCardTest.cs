using Godot;

/// <summary>
/// Tries a living card's art and mask: the art as drawn, the mask, each effect alone, and all of them together. Set
/// Art and Mask in the inspector, then run it with F6. How to draw them: docs/Living card guide.txt
/// </summary>
public partial class LivingCardTest : Control
{
    [ExportGroup("Per card")]
    [Export] public Texture2D? Art { get; set; }
    [Export] public Texture2D? Mask { get; set; }

    [ExportGroup("Shared patterns")]
    [Export] public Texture2D? Flow { get; set; }
    [Export] public Texture2D? ShinePattern { get; set; }
    [Export] public Texture2D? GlowPattern { get; set; }

    [ExportGroup("Strength")]
    [Export] public Shader? Shader { get; set; }
    /// <summary>The furthest the art is pushed, as a ratio of its size.</summary>
    [Export(PropertyHint.Range, "0,0.2,0.0005")] public float Sway { get; set; } = 0.0175f;
    [Export(PropertyHint.Range, "0,4,0.05")] public float Shine { get; set; } = 1.1f;
    [Export(PropertyHint.Range, "0,4,0.05")] public float Glow { get; set; } = 0.9f;
    [Export] public Color GlowColor { get; set; } = new(1, 0.45f, 0.85f);
    [Export(PropertyHint.Range, "0.5,30,0.5")] public float LoopSeconds { get; set; } = 4;

    public override void _Ready()
    {
        if (Art is null || Mask is null || Flow is null || ShinePattern is null || GlowPattern is null || Shader is null)
        {
            GD.PushError($"{nameof(LivingCardTest)} needs all its textures and its shader: set them in the inspector");
            return;
        }

        GetNode<TextureRect>("%Original").Texture = Art;
        GetNode<TextureRect>("%MaskOnly").Texture = Mask;
        Animate(GetNode<TextureRect>("%SwayOnly"), sway: Sway);
        Animate(GetNode<TextureRect>("%ShineOnly"), shine: Shine);
        Animate(GetNode<TextureRect>("%GlowOnly"), glow: Glow);
        Animate(GetNode<TextureRect>("%Together"), Sway, Shine, Glow);
    }

    void Animate(TextureRect picture, float sway = 0, float shine = 0, float glow = 0)
    {
        var material = new ShaderMaterial { Shader = Shader };
        material.SetShaderParameter("mask", Mask!);
        material.SetShaderParameter("flow", Flow!);
        material.SetShaderParameter("shine_pattern", ShinePattern!);
        material.SetShaderParameter("glow_pattern", GlowPattern!);
        material.SetShaderParameter("sway", sway);
        material.SetShaderParameter("shine", shine);
        material.SetShaderParameter("glow", glow);
        material.SetShaderParameter("glow_color", GlowColor);
        material.SetShaderParameter("loop_seconds", LoopSeconds);
        picture.Texture = Art;
        picture.Material = material;
    }
}
