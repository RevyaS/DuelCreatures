using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.YuGiOh.Cards;

/// <summary>YuGiOh's decks: a Main Deck and an Extra Deck; which of them a card goes in follows from the card.</summary>
public sealed class YuGiOhDecks() : FactoryDeckGame<YuGiOhCard, YuGiOhDeckBuilder>(typeof(YuGiOhCardsFactory))
{
    public override DeckFormat Format => YuGiOhDeckFormat.Standard;

    public override IReadOnlyList<DeckCategory> Categories { get; } =
    [
        new("Monsters", card => card is YuGiOhMonsterCard and not YuGiOhExtraDeckMonsterCard),
        new("Spells", card => card is YuGiOhSpellCard),
        new("Traps", card => card is YuGiOhTrapCard),
        new("Fusion", card => card is YuGiOhFusionMonsterCard),
        new("Xyz", card => card is YuGiOhXYZMonsterCard),
        new("Link", card => card is YuGiOhLinkMonsterCard),
    ];

    public override DeckSection SectionOf(CardBase card)
        => YuGiOhDeckBuilder.IsExtraDeckCard((YuGiOhCard)card) ? YuGiOhDeckFormat.ExtraDeck : YuGiOhDeckFormat.MainDeck;

    public override int RankOf(CardBase card) => card switch
    {
        YuGiOhNormalMonsterCard monster => monster.Level,
        YuGiOhFusionMonsterCard fusion => fusion.Level,
        YuGiOhXYZMonsterCard xyz => xyz.Rank,
        _ => 0,
    };

    public override IReadOnlyList<(string Name, Func<YuGiOhDeckBuilder> Build)> TrialDecks { get; } =
    [
        ("Exosister Tactical Try Deck", () => YuGiOhDeckFactory.ExosisterTacticalTryDeck),
        ("Cyber Dragon Tactical Try Deck", () => YuGiOhDeckFactory.CyberDragonTacticalTryDeck),
    ];

    protected override IEnumerable<CardBase> CardsOf(YuGiOhDeckBuilder deck) => deck.MainDeck.GetCards().Concat(deck.ExtraDeck.GetCards());

    public override YuGiOhDeckBuilder Build(DeckInfo deck)
    {
        var builder = YuGiOhDeckBuilder.Create();
        foreach(var (cardId, count) in deck.Cards) builder.AddCards(Cards.Get(cardId), count);
        return builder;
    }
}
