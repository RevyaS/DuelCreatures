using System;
using Godot;

/// <summary>One Imaginary Gift to pick: its picture (%Picture) in its own shape, upright or lying, over its name (%Label). A tap anywhere on it is <see cref="Pressed"/>.</summary>
[Tool]
public partial class GiftOption : VBoxContainer, IChoiceOption
{
    /// <summary>The longer side of its picture; the picture takes a square of it, so upright and lying ones line up.</summary>
    [Export(PropertyHint.Range, "100, 1000, 1")] public float PictureSide { get; set { field = value; Render(); } } = 294;

    [Export] public GiftLook? Look { get; set { field = value; Render(); } }

    public event Action? Pressed;

    public override void _Ready()
    {
        Render();
        if(!Engine.IsEditorHint()) GetNode<GestureDetector>("%Taps").Tapped += () => Pressed?.Invoke();
    }

    private void Render()
    {
        if(!IsNodeReady() || Look is not { } look) return;
        GetNode<Control>("%Room").CustomMinimumSize = new(PictureSide, PictureSide);
        var picture = GetNode<GiftPicture>("%Picture");
        picture.CustomMinimumSize = look.SizeWithin(PictureSide);
        picture.Look = look;
        GetNode<Label>("%Label").Text = look.Name;
    }
}
