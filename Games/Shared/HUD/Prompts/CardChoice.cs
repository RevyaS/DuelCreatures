/// <summary>
/// One answer on a <see cref="CardChoicePanel"/>: <paramref name="Value"/>, shown as the card under
/// <paramref name="Label"/>, face up or down (<paramref name="FaceUp"/>) and upright or lying sideways
/// (<paramref name="Sideways"/>), as the card would be once answered (e.g. Set: face down, sideways).
/// </summary>
public sealed record CardChoice<T>(T Value, string Label, bool FaceUp, bool Sideways);
