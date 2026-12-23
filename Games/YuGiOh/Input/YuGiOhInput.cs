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
    /// <summary>The location tags on cards offered to pick.</summary>
    public YuGiOhCardTags CardTags { get; } = cardTags;
    /// <summary>How a card goes, picked by its look (Summon or Set, Attack or Defense Position): the provider's %CardChoice.</summary>
    public CardChoicePanel CardChoice { get; } = player.GetNode<CardChoicePanel>("%CardChoice");
    /// <summary>A Yes or No question about cards (e.g. "Special Summon it?"): the provider's %CardPrompt.</summary>
    public CardPromptScreen CardPrompt { get; } = player.GetNode<CardPromptScreen>("%CardPrompt");

    /// <summary>The links of the chain building now, first to last (kept by the input provider from the chain events).</summary>
    public List<ChainLink> Chain { get; } = [];
    /// <summary>The skills being used now, any player's, oldest first (kept by the input provider from SkillUseStarted / SkillUseEnded).</summary>
    public List<SkillRun> Runs { get; } = [];

    /// <summary>The tag of the place holding <paramref name="card"/>, either player's; null when none does.</summary>
    public CardTag? TagOf(CardBase card) => CardTags.For(card, PlayArea) ?? CardTags.For(card, OpponentPlayArea);

    /// <summary>The monster, spell or trap zone (either player's) holding <paramref name="card"/>; null when it isn't on the field.</summary>
    public ICardSpace? ZoneOnField(CardBase card)
        => new[] { PlayArea, OpponentPlayArea }
            .SelectMany(area => area.MonsterZones.Cast<ICardSpace>().Concat(area.ExtraMonsterZones).Concat(area.SpellAndTrapZones).Append(area.FieldZone))
            .FirstOrDefault(zone => ZoneSnapshot.Of(zone).Cards.Any(shown => ReferenceEquals(shown.Card, card)));

    /// <summary>
    /// The card of the skill a step belongs to (e.g. the card whose "Apply 1 of the following" is asking), among the
    /// skills being used, the latest first; else the latest skill's card.
    /// </summary>
    public CardBase? CardAsking(Step step)
    {
        var runs = Enumerable.Reverse(Runs).ToList();
        var owner = runs.FirstOrDefault(run => Contains(run.Skill.Steps, step));
        return (owner ?? runs.FirstOrDefault())?.Self;
    }

    private static bool Contains(IEnumerable<Step> steps, Step step) => steps.Any(candidate => ReferenceEquals(candidate, step)
        || candidate is OptionChoice choice && choice.Options.Any(option => Contains(option.Then, step)));
}
