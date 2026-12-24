using System.Collections.Generic;
using Godot;

/// <summary>
/// Lines drawn between zones on the board (e.g. an attack and its boost), each an <see cref="IndicatorScene"/>
/// (an AttackIndicator) from the centre of one control to the centre of another. Put it over the board, full size;
/// it never takes the mouse. A game's component decides when to draw and clear them.
/// </summary>
public partial class ZoneLinesLayer : Control
{
    /// <summary>The line drawn: an AttackIndicator scene (a Path2D whose curve is set from start to end).</summary>
    [Export] public PackedScene? IndicatorScene { get; set; }

    readonly List<AttackIndicator> lines = [];
    readonly List<IZoneView> targets = [];

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Draws a line from <paramref name="from"/>'s centre to <paramref name="to"/>'s, moving at <paramref name="speed"/>, its arrows scaled by <paramref name="textureScale"/>.</summary>
    public void Draw(Control from, Control to, float speed, float textureScale)
    {
        if(IndicatorScene is null) return;
        var line = IndicatorScene.Instantiate<AttackIndicator>();
        AddChild(line);
        // Its curve is in this layer's coordinates, and its own (not the scene's shared one)
        line.Position = Vector2.Zero;
        line.Curve = new Curve2D();
        line.Curve.AddPoint(CentreOf(from));
        line.Curve.AddPoint(CentreOf(to));
        line.Speed = speed;
        line.TextureScale = textureScale;
        line.Show();
        line.Active = true;
        lines.Add(line);
    }

    /// <summary>Shows <paramref name="zone"/> as targeted (IZoneView.SetTargeted: a block, Vanguard's arrows) until <see cref="Clear"/>.</summary>
    public void Target(IZoneView zone)
    {
        zone.SetTargeted(true);
        targets.Add(zone);
    }

    /// <summary>Removes every line drawn; the targets stay marked.</summary>
    protected void ClearLines()
    {
        foreach(var line in lines)
        {
            if(IsInstanceValid(line)) line.QueueFree();
        }
        lines.Clear();
    }

    /// <summary>Removes every line drawn, and every target marked.</summary>
    public void Clear()
    {
        ClearLines();
        foreach(var zone in targets)
        {
            if(zone is GodotObject node && IsInstanceValid(node)) zone.SetTargeted(false);
        }
        targets.Clear();
    }

    /// <summary>The centre of <paramref name="control"/>, in this layer's coordinates.</summary>
    protected Vector2 CentreOf(Control control) => GetGlobalTransform().AffineInverse() * (control.GetGlobalTransform() * (control.Size / 2));
}
