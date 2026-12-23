using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;

/// <summary>Everything Vanguard's strategies and prompts work with: what every game has (GameInput), and Vanguard's own screens.</summary>
public sealed class VanguardInput(
    VanguardInputProvider player,
    VanguardTriggerSelectView triggerSelect,
    VanguardGuardView guardView,
    VanguardCardTags cardTags)
    : GameInput<VanguardInputProvider, VanguardGameSession, VanguardPlayArea, VanguardBoardView>(player)
{
    public VanguardTriggerSelectView TriggerSelect { get; } = triggerSelect;
    public VanguardGuardView GuardView { get; } = guardView;
    public VanguardCardTags CardTags { get; } = cardTags;

    /// <summary>The tag of the zone holding <paramref name="card"/>, either player's; null when none does.</summary>
    public CardTag? TagOf(CardBase card)
        => TagIn(PlayArea, card) ?? TagIn(OpponentPlayArea, card);

    private CardTag? TagIn(VanguardPlayArea area, CardBase card) => area.FindZoneOf(card) is { } zone ? CardTags.For(zone, area) : null;

    /// <summary>The circle whose unit <paramref name="card"/> is, either player's; null when it isn't a unit.</summary>
    public UnitCircle? CircleOf(CardBase card) => Session.Game.Board.FindZoneOf(card) as UnitCircle;
}
