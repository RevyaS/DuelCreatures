using Godot;

/// <summary>An arrow going from one point to another over and over, until it's hidden or removed (e.g. Vanguard's BoostArrow).</summary>
public interface ILoopingArrow
{
    /// <summary>Starts going from <paramref name="from"/> to <paramref name="to"/> (in its parent's coordinates).</summary>
    void Loop(Vector2 from, Vector2 to);
}
