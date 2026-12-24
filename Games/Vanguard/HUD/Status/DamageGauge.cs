using System;
using Godot;

/// <summary>
/// Damage as slanted cells in a row, one filled per damage. Every filled cell has the colour of how much damage there is,
/// so the danger shows at a glance. Drawn, so it's sharp at any size; it only shows what it's given.
/// </summary>
[Tool]
[GlobalClass]
public partial class DamageGauge : Control
{
    /// <summary>How many cells are filled.</summary>
    [Export(PropertyHint.Range, "0,6,1,or_greater")] public int Damage { get; set { field = value; QueueRedraw(); } }

    /// <summary>The filled cells' colour at 1 damage, at 2, and so on; one cell is drawn per colour.</summary>
    [Export] public Color[] FillColors { get; set { field = value; UpdateMinimumSize(); QueueRedraw(); } } =
    [
        new("29c7e8"), new("29c7e8"), new("35d07f"), new("ffd23c"), new("ff8a1f"), new("e81c0c"),
    ];

    [Export] public Color EmptyColor { get; set { field = value; QueueRedraw(); } } = new("080f2a");
    [Export] public Color FrameColor { get; set { field = value; QueueRedraw(); } } = new("d9dde6");
    [Export(PropertyHint.Range, "0,8,0.5")] public float FrameWidth { get; set { field = value; QueueRedraw(); } } = 2;

    /// <summary>One cell's width and height, its slant included.</summary>
    [Export] public Vector2 CellSize { get; set { field = value; UpdateMinimumSize(); QueueRedraw(); } } = new(68, 40);

    /// <summary>How far a cell's top is moved sideways from its bottom.</summary>
    [Export] public float Slant { get; set { field = value; UpdateMinimumSize(); QueueRedraw(); } } = 24;

    /// <summary>The gap between two cells.</summary>
    [Export] public float Gap { get; set { field = value; UpdateMinimumSize(); QueueRedraw(); } } = 6;

    /// <summary>Leans to the left instead of the right.</summary>
    [Export] public bool Mirrored { get; set { field = value; QueueRedraw(); } }

    // From one cell to the next: they lean into each other
    float Step => CellSize.X - Slant + Gap;

    public override Vector2 _GetMinimumSize() => new(Slant + FillColors.Length * Step - Gap, CellSize.Y);

    public override void _Draw()
    {
        var origin = (Size - _GetMinimumSize()) / 2;
        var filled = Math.Clamp(Damage, 0, FillColors.Length);
        for(int i = 0; i < FillColors.Length; i++)
        {
            var corner = origin + new Vector2(i * Step, 0);
            var (top, bottom) = Mirrored ? (0f, Slant) : (Slant, 0f);
            var width = CellSize.X - Slant;
            Vector2[] cell =
            [
                corner + new Vector2(top, 0), corner + new Vector2(top + width, 0),
                corner + new Vector2(bottom + width, CellSize.Y), corner + new Vector2(bottom, CellSize.Y),
            ];
            DrawColoredPolygon(cell, i < filled ? FillColors[filled - 1] : EmptyColor);
            if(FrameWidth > 0) DrawPolyline([..cell, cell[0], cell[1]], FrameColor, FrameWidth, antialiased: true);
        }
    }
}
