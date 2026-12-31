namespace DuelCreatures.Data;

/// <summary>
/// The number a card's art may have after its name. It <paramref name="IsNeeded"/> when the name alone is the art of
/// another card (a Vanguard V card named like an original).
/// </summary>
public readonly record struct ArtNumber(string CardNumber, bool IsNeeded);
