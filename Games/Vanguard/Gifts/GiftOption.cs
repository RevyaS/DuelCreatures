using System;
using Godot;

/// <summary>One Imaginary Gift to pick: its picture (%Picture) in its own shape, upright or lying, and what it does (%Description).</summary>
[Tool]
public partial class GiftOption : PanelContainer
{
    /// <summary>Around it as it isn't picked, and as it is.</summary>
    [Export] public StyleBox? Normal { get; set { field = value; Render(); } }
    [Export] public StyleBox? PickedBox { get; set { field = value; Render(); } }
    /// <summary>The longer side of its picture; the picture takes a square of it, so upright and lying ones line up.</summary>
    [Export(PropertyHint.Range, "100, 1000, 1")] public float PictureSide { get; set { field = value; Render(); } } = 440;

    [Export] public GiftLook? Look { get; set { field = value; Render(); } }
    [Export] public bool Picked { get; set { field = value; Render(); } }

    public event Action? Pressed;

    public override void _Ready()
    {
        Render();
        if(!Engine.IsEditorHint()) GetNode<GestureDetector>("%Taps").Tapped += () => Pressed?.Invoke();
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        if((Picked ? PickedBox : Normal) is { } box) AddThemeStyleboxOverride("panel", box);
        if(Look is not { } look) return;
        GetNode<Control>("%Room").CustomMinimumSize = new(PictureSide, PictureSide);
        var picture = GetNode<GiftPicture>("%Picture");
        picture.CustomMinimumSize = look.SizeWithin(PictureSide);
        picture.Look = look;
        GetNode<Label>("%Description").Text = look.Description;
    }
}
