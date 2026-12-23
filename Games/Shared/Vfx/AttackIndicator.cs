using Godot;
using System;
using System.ComponentModel.DataAnnotations;

[Tool]
public partial class AttackIndicator : Path2D
{
    Sprite2D? sprite;
    PathFollow2D? follow;
    // Looked up when used: in the editor, rebuilding the C# project resets these fields while the node stays ready
    Sprite2D Sprite2D => sprite ??= GetNode<Sprite2D>($"%{nameof(Sprite2D)}");
    PathFollow2D PathFollow2D => follow ??= GetNode<PathFollow2D>($"%{nameof(PathFollow2D)}");

    int TextureHeight, TextureWidth;

    [Export]
    public bool Active = false;
    [Export]
    public float Speed = 0.2f; // Progress per second
    
    [Export]
    public float TextureScale { get; set { field = value; Render(); } } = 1f; // Progress per second

    private void Render()
    {
        if(!IsInsideTree()) return;
        Sprite2D.Scale = new(TextureScale, TextureScale);
    }

    public override void _Ready()
    {
        TextureHeight = Sprite2D.Texture.GetHeight();
        TextureWidth = Sprite2D.Texture.GetWidth();
        VisibilityChanged += OnVisibilityChanged;
        Render();
    }

    private void OnVisibilityChanged()
    {
        Active = Visible;
    }

    public override void _Process(double delta)
    {
        if(Engine.IsEditorHint()) return;

        if(!Active)
        {
            PathFollow2D.ProgressRatio = 0;
            return;
        }

        PathFollow2D.ProgressRatio += (float)(Speed * delta);

        var length = Curve.GetBakedLength();
        var progressRatio = PathFollow2D.ProgressRatio;
        var progressDistance = length * progressRatio;
        var remainingDistance = length - progressDistance;

        var target = TextureHeight / 2;
        var spriteReductionTop = Math.Max(target - remainingDistance, 0);
        var spriteReductionRangeTop = spriteReductionTop / TextureHeight;

        var remainingWidth = Math.Max(target - progressDistance, 0);
        var spriteReductionRangeBottom = remainingWidth / TextureHeight;


        ((ShaderMaterial)Sprite2D.Material).SetShaderParameter("heightReductionTop", spriteReductionRangeTop);
        ((ShaderMaterial)Sprite2D.Material).SetShaderParameter("heightReductionBottom", spriteReductionRangeBottom);
    }
}
