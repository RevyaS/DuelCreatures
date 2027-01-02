using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Bots;
using ArC.CardGames.YuGiOh.Cards;

/// <summary>YuGiOh's decks: a Main Deck and an Extra Deck; which of them a card goes in follows from the card.</summary>
public sealed class YuGiOhDecks(Func<Profile?>? profile = null) : FactoryDeckGame<YuGiOhCard, YuGiOhDeckBuilder>(profile, typeof(YuGiOhCardsFactory))
{
    public override DeckFormat Format => YuGiOhDeckFormat.Standard;

    public override IReadOnlyList<DeckCategory> Categories { get; } =
    [
        new("Monsters", card => card is YuGiOhMonsterCard and not YuGiOhExtraDeckMonsterCard),
        new("Spells", card => card is YuGiOhSpellCard),
        new("Traps", card => card is YuGiOhTrapCard),
        new("Fusion", card => card is YuGiOhFusionMonsterCard),
        new("Synchro", card => card is YuGiOhSynchroMonsterCard),
        new("Xyz", card => card is YuGiOhXYZMonsterCard),
        new("Link", card => card is YuGiOhLinkMonsterCard),
    ];

    public override IReadOnlyList<DeckFilter> Filters { get; } =
    [
        // One group: no card has two of them, so picking Lv4 and Rank 4 shows both
        new("Level / Rank / Link", card => card switch
        {
            IHasLevel monster => [ new($"Lv{monster.Level}", monster.Level) ],
            YuGiOhXYZMonsterCard xyz => [ new($"Rank {xyz.Rank}", 100 + xyz.Rank) ],
            YuGiOhLinkMonsterCard link => [ new($"Link {link.LinkRating}", 200 + link.LinkRating) ],
            _ => [],
        }),
        new("Type", card => TypesOf(card).Where(type => type.IsRace()).Select(Value)),
        new("Attribute", card => card is YuGiOhMonsterCard monster ? [ Value(monster.Attribute) ] : []),
        // Fusion, Synchro, Xyz and Link are categories
        new("Ability", card => TypesOf(card).Where(type => !type.IsRace() && type is not (MonsterType.FUSION or MonsterType.SYNCHRO or MonsterType.XYZ or MonsterType.LINK)).Select(Value)),
        new("Spell / Trap", card => card switch
        {
            YuGiOhSpellCard spell => [ new($"{CardDetailsView.Words(spell.Property)} Spell", (int)spell.Property) ],
            // "Counter Trap" says Trap already
            YuGiOhTrapCard { Property: TrapProperty.COUNTER_TRAP } => [ new("Counter Trap", 102) ],
            YuGiOhTrapCard trap => [ new($"{CardDetailsView.Words(trap.Property)} Trap", 100 + (int)trap.Property) ],
            _ => [],
        }),
        new("Archetype", card => ((YuGiOhCard)card).Archetypes.Select(Value)),
    ];

    private static MonsterType[] TypesOf(CardBase card) => card is YuGiOhMonsterCard monster ? monster.Types : [];
    private static FilterValue Value<TEnum>(TEnum value) where TEnum : struct, Enum => new(CardDetailsView.Words(value));

    public override DeckSection SectionOf(CardBase card)
        => YuGiOhDeckBuilder.IsExtraDeckCard((YuGiOhCard)card) ? YuGiOhDeckFormat.ExtraDeck : YuGiOhDeckFormat.MainDeck;

    public override int RankOf(CardBase card) => card switch
    {
        IHasLevel monster => monster.Level,
        YuGiOhXYZMonsterCard xyz => xyz.Rank,
        _ => 0,
    };

    public override IReadOnlyList<(string Name, Func<YuGiOhDeckBuilder> Build)> TrialDecks { get; } =
    [
        ("Exosister Tactical Try Deck", () => YuGiOhDeckFactory.ExosisterTacticalTryDeck),
        ("Cyber Dragon Tactical Try Deck", () => YuGiOhDeckFactory.CyberDragonTacticalTryDeck),
        ("Structure Deck: Pulse of the King", () => PulseOfTheKingStructureDeckBot.Deck),
    ];

    protected override IEnumerable<CardBase> CardsOf(YuGiOhDeckBuilder deck) => deck.MainDeck.GetCards().Concat(deck.ExtraDeck.GetCards());

    public override YuGiOhDeckBuilder Build(DeckInfo deck)
    {
        var builder = YuGiOhDeckBuilder.Create();
        foreach(var (cardId, count) in deck.Cards) builder.AddCards(Cards.Get(cardId), count);
        return builder;
    }
}
