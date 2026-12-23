/// <summary>A deck listed in a <see cref="GameTab"/>.</summary>
public interface IDeckChoice
{
    string Label { get; }
    /// <summary>Whether it can be picked (e.g. an incomplete deck can't).</summary>
    bool Playable => true;
}
