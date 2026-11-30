using Godot;

/// <summary>
/// How a FieldFocus fits the board, given by the screen holding it (its exports, saved in each game's scene). FieldFocus
/// reads these each time it fits or draws, so it never holds a copy that could go stale (e.g. after a C# rebuild).
/// </summary>
public interface IFieldFit
{
    /// <summary>1 fits the play areas into the rect; more zooms in.</summary>
    float FieldZoom { get; }
    float FieldMarginTop { get; }
    float FieldMarginBottom { get; }
    float FieldMarginSides { get; }
    /// <summary>Where a zoom above 1 is centred, as a fraction of the play areas; null centres on the offered spaces.</summary>
    Vector2? ZoomCenter { get; }
    /// <summary>Outlines the fitted rect while the game runs too.</summary>
    bool ShowFitRect { get; }
}
