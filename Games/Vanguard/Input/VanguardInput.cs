using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;

/// <summary>Everything Vanguard's strategies and prompts work with: what every game has (GameInput), and Vanguard's own screens.</summary>
public sealed class VanguardInput(
    VanguardInputProvider player,
    SelectFromCardList cardPicker,
    VanguardTriggerSelectScreen triggerSelect,
    VanguardGuardScreen guardScreen,
    VanguardCardTags cardTags)
    : GameInput<VanguardInputProvider, VanguardGameSession, VanguardPlayArea, VanguardBoardView>(player)
{
    /// <summary>Picking cards from a list, then Confirm (a heal, a soul blast, cards from the hand for a skill).</summary>
    public SelectFromCardList CardPicker { get; } = cardPicker;
    /// <summary>Where a trigger's unit is picked, with the battle on top.</summary>
    public VanguardTriggerSelectScreen TriggerSelect { get; } = triggerSelect;
    /// <summary>Where guardians and interceptors are picked.</summary>
    public VanguardGuardScreen GuardScreen { get; } = guardScreen;
    /// <summary>The location tags on cards offered to pick.</summary>
    public VanguardCardTags CardTags { get; } = cardTags;

    /// <summary>The tag of the zone holding <paramref name="card"/>, either player's; null when none does.</summary>
    public CardTag? TagOf(CardBase card)
    {
        foreach(var area in new[] { PlayArea, OpponentPlayArea })
        {
            var zone = area.Zones.FirstOrDefault(zone => zone is ICardSource source && source.Holds(card));
            if(zone is not null) return CardTags.For(zone, area);
        }
        return null;
    }

    /// <summary>The circle whose unit <paramref name="card"/> is, either player's; null when it isn't a unit.</summary>
    public UnitCircle? CircleOf(CardBase card)
        => new[] { PlayArea, OpponentPlayArea }
            .SelectMany(area => area.Rearguards.Cast<UnitCircle>().Prepend(area.Vanguard))
            .FirstOrDefault(circle => ReferenceEquals(circle.Card, card));
}
