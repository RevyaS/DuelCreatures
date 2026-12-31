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

    /// <summary>The tag of the zone holding <paramref name="card"/>, either player's; null when none does, or on the guard zone, which has no tag.</summary>
    public CardTag? TagOf(CardBase card)
        => TagIn(PlayArea, card, opponents: false) ?? TagIn(OpponentPlayArea, card, opponents: true);

    private CardTag? TagIn(VanguardPlayArea area, CardBase card, bool opponents) => area.FindZoneOf(card) is { } zone and not GuardZone ? CardTags.For(zone, area, opponents) : null;

    /// <summary>The tag of <paramref name="circle"/>, one of the player's own.</summary>
    public CardTag TagOf(RearGuard circle) => CardTags.For(circle, PlayArea, opponents: false);

    /// <summary>The circle whose unit <paramref name="card"/> is, either player's; null when it isn't a unit.</summary>
    public UnitCircle? CircleOf(CardBase card) => Session.Game.Board.FindZoneOf(card) as UnitCircle;
}
