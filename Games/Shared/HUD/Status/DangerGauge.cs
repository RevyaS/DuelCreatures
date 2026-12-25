using System;
using Godot;

/// <summary>
/// How close a player is to losing (their damage, their level), as slanted cells in a row. Every filled cell has the colour
/// of how many are filled, so the danger shows at a glance. Drawn, so it's sharp at any size; it only shows what it's given.
/// </summary>
[Tool]
[GlobalClass]
public partial class DangerGauge : Control
{
    /// <summary>How many cells are filled.</summary>
    [Export(PropertyHint.Range, "0,6,1,or_greater")] public int Value { get; set { field = value; QueueRedraw(); } }

    /// <summary>The top of the filled cells when 1 is filled, when 2 are, and so on; one cell is drawn per colour.</summary>
    [Export] public Color[] FillColors { get; set { field = value; UpdateMinimumSize(); QueueRedraw(); } } =
    [
        new("ffe600"), new("ffe600"), new("ffe600"), new("ffa000"), new("ff6400"), new("ff3800"),
    ];

    /// <summary>The bottom of the filled cells, which <see cref="FillColors"/> fade into.</summary>
    [Export] public Color[] ShadeColors { get; set { field = value; QueueRedraw(); } } =
    [
        new("b87a00"), new("b87a00"), new("b87a00"), new("c04a00"), new("b02000"), new("9c0c00"),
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
        var filled = Math.Clamp(Value, 0, FillColors.Length);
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
            var color = filled - 1;
            var light = i < filled ? FillColors[color] : EmptyColor;
            var shade = i >= filled ? EmptyColor : color < ShadeColors.Length ? ShadeColors[color] : light;
            DrawPolygon(cell, [light, light, shade, shade]);
            if(FrameWidth > 0) DrawPolyline([..cell, cell[0], cell[1]], FrameColor, FrameWidth, antialiased: true);
        }
    }
}
