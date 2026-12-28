using Godot;

/// <summary>How one Imaginary Gift looks: its art once there is any, and until then its name and color.</summary>
[GlobalClass]
[Tool]
public partial class GiftLook : Resource
{
    [Export] public string Name { get; set; } = "";
    /// <summary>What its badge on a circle reads.</summary>
    [Export] public string ShortName { get; set; } = "";
    /// <summary>What it does, under its picture when it's picked.</summary>
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
    [Export] public Color Color { get; set; } = Colors.White;
    /// <summary>The marker's (or card's) picture, upright or lying: it's shown in its own shape. None: a card in its color, with its name.</summary>
    [Export] public Texture2D? Picture { get; set; }
    /// <summary>Without a <see cref="Picture"/>: the marker lies on its side.</summary>
    [Export] public bool Lying { get; set; }
    /// <summary>What marks a circle; none: its short name, in its color.</summary>
    [Export] public Texture2D? Badge { get; set; }

    /// <summary>Its picture's size with its longer side <paramref name="side"/> long.</summary>
    public Vector2 SizeWithin(float side)
    {
        var shape = Picture?.GetSize() ?? (Lying ? new(SizeConstants.CardDefaultSize.Y, SizeConstants.CardDefaultSize.X) : SizeConstants.CardDefaultSize);
        return shape * side / Mathf.Max(shape.X, shape.Y);
    }
}
