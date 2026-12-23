using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Skills;
using ArC.CardGames.YuGiOh;

/// <summary>Everything YuGiOh's strategies and prompts work with: what every game has (GameInput), its swipe-up picker with the chain, and the game going on.</summary>
public sealed class YuGiOhInput(
    YuGiOhInputProvider player,
    YuGiOhSwipeUpPicker swipeUp,
    YuGiOhCardTags cardTags)
    : GameInput<YuGiOhInputProvider, YuGiOhGameSession, YuGiOhPlayArea, YuGiOhBoardView>(player)
{
    /// <summary>Where one effect or option is picked by swiping its card up, the chain shown above while responding.</summary>
    public YuGiOhSwipeUpPicker SwipeUp { get; } = swipeUp;
    public YuGiOhCardTags CardTags { get; } = cardTags;
    /// <summary>How a card goes, picked by its look (Summon or Set, Attack or Defense Position): the provider's %CardChoice.</summary>
    public CardChoicePanel CardChoice { get; } = player.GetNode<CardChoicePanel>("%CardChoice");

    /// <summary>The links of the chain building now, first to last (kept by the input provider from the chain events).</summary>
    public List<ChainLink> Chain { get; } = [];

    /// <summary>The tag of the place holding <paramref name="card"/>, either player's; null when none does.</summary>
    public CardTag? TagOf(CardBase card) => CardTags.For(card, PlayArea) ?? CardTags.For(card, OpponentPlayArea);

    /// <summary>The monster, spell or trap zone (either player's) holding <paramref name="card"/>; null when it isn't on the field.</summary>
    public ICardSpace? ZoneOnField(CardBase card)
        => new[] { PlayArea, OpponentPlayArea }
            .SelectMany(area => area.MonsterZones.Cast<ICardSpace>().Concat(area.ExtraMonsterZones).Concat(area.SpellAndTrapZones).Append(area.FieldZone))
            .FirstOrDefault(zone => ZoneSnapshot.Of(zone).Cards.Any(shown => ReferenceEquals(shown.Card, card)));
}
