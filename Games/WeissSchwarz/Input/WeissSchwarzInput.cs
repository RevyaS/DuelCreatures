using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.WeissSchwarz;

/// <summary>Everything Weiss Schwarz's strategies and prompts work with: what every game has (GameInput) and its card tags.</summary>
public sealed class WeissSchwarzInput(WeissSchwarzInputProvider player, WeissSchwarzCardTags cardTags)
    : GameInput<WeissSchwarzInputProvider, WeissSchwarzGameSession, WeissSchwarzPlayArea, WeissSchwarzBoardView>(player)
{
    /// <summary>The location tags on cards offered to pick (WeissSchwarzCardTags.tres).</summary>
    public WeissSchwarzCardTags CardTags { get; } = cardTags;

    /// <summary>The tag of the place holding <paramref name="card"/>, either player's; null when none does.</summary>
    public CardTag? TagOf(CardBase card) => CardTags.For(card, PlayArea) ?? CardTags.For(card, OpponentPlayArea);

    /// <summary>Whether <paramref name="card"/> is a character on the stage, either player's.</summary>
    public bool OnStage(CardBase card)
        => new[] { PlayArea, OpponentPlayArea }.Any(area => area.StagePositions.Any(stage => ReferenceEquals(stage.InPlay?.Card, card)));
}
