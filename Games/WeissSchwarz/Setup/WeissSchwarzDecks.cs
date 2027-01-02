using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.WeissSchwarz;

/// <summary>Weiss Schwarz's decks: one deck, with a limited number of climaxes.</summary>
public sealed class WeissSchwarzDecks(Func<Profile?>? profile = null) : FactoryDeckGame<WeissSchwarzCard, WeissSchwarzDeckBuilder>(profile, typeof(WeissSchwarzCardFactory))
{
    public override DeckFormat Format => WeissSchwarzDeckFormat.Standard;

    public override IReadOnlyList<DeckCategory> Categories { get; } =
    [
        ..Enumerable.Range(0, 4).Select(level => new DeckCategory($"Lv{level}", card => card is IHasLevel leveled && leveled.Level == level)),
        new("Climax", WeissSchwarzDeckFormat.Climax.Includes, WeissSchwarzDeckFormat.Climax.Count.Max),
        new("Events", card => card is WeissSchwarzEventCard),
    ];

    public override IReadOnlyList<DeckFilter> Filters { get; } =
    [
        new("Trait", card => card is WeissSchwarzCharacterCard character ? character.Traits.Select(trait => new FilterValue(trait.Name)) : []),
        new("Color", card => [ new(CardDetailsView.Words(((WeissSchwarzCard)card).Color)) ]),
        new("Cost", card => card is IHasStockCost cost ? [ new($"Cost {cost.Cost}", cost.Cost) ] : []),
        new("Trigger", card => ((WeissSchwarzCard)card).Trigger is not WeissSchwarzTrigger.NONE and var trigger ? [ new(CardDetailsView.Words(trigger)) ] : []),
    ];

    public override DeckSection SectionOf(CardBase card) => WeissSchwarzDeckFormat.MainDeck;

    public override int RankOf(CardBase card) => card is IHasStockCost cost ? cost.Cost : 0;

    public override IReadOnlyList<(string Name, Func<WeissSchwarzDeckBuilder> Build)> TrialDecks { get; } =
    [
        ("NIKKE Trial Deck", () => WeissSchwarzDeckFactory.NIKKETrialDeck),
        ("Brown Dust 2 Trial Deck", () => WeissSchwarzDeckFactory.BrownDust2TrialDeck),
    ];

    protected override IEnumerable<CardBase> CardsOf(WeissSchwarzDeckBuilder deck) => deck.MainDeck.GetCards();

    public override WeissSchwarzDeckBuilder Build(DeckInfo deck)
    {
        var builder = WeissSchwarzDeckBuilder.Create();
        foreach(var (cardId, count) in deck.Cards) builder.AddCard(Cards.Get(cardId), count);
        return builder;
    }
}
