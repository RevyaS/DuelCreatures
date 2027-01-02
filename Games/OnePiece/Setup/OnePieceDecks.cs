using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Setup;
using ArC.Common.Attributes;

/// <summary>One Piece's decks: a Leader, a main deck in the Leader's colors, and a DON!! deck.</summary>
public sealed class OnePieceDecks(Func<Profile?>? profile = null) : FactoryDeckGame<OnePieceCard, OnePieceDeckBuilder>(profile, typeof(OnePieceCardFactory))
{
    public override DeckFormat Format => OnePieceDeckFormat.Standard;

    public override IReadOnlyList<DeckCategory> Categories { get; } =
    [
        new("Leaders", card => card is OnePieceLeaderCard),
        new("Characters", card => card is OnePieceCharacterCard),
        new("Events", card => card is OnePieceEventCard),
        new("Stages", card => card is OnePieceStageCard),
        new("DON!!", card => card is OnePieceDonCard, OnePieceDeckFormat.DonDeck.Size.Max),
    ];

    public override DeckSection? LeadSection => OnePieceDeckFormat.Leader;
    public override string LeadName => "Leader";
    public override string LeadRule => "Only a Leader card can be the Leader";
    public override bool CanLead(CardBase card) => card is OnePieceLeaderCard;

    public override IReadOnlyList<DeckFilter> Filters { get; } =
    [
        new("Color", card => ColorsOf(card).Select(color => new FilterValue(CardDetailsView.Words(color), (int)color))),
        new("Cost", card => card is IHasCost cost ? [ new($"Cost {cost.Cost}", cost.Cost) ] : []),
        new("Counter", card => card is OnePieceCharacterCard { Counter: > 0 and var counter } ? [ new($"+{counter}", counter) ] : []),
        new("Type", card => ((OnePieceCard)card).Types.Select(type => new FilterValue(type.GetEnumName()))),
    ];

    public override DeckSection SectionOf(CardBase card) => card switch
    {
        OnePieceLeaderCard => OnePieceDeckFormat.Leader,
        OnePieceDonCard => OnePieceDeckFormat.DonDeck,
        _ => OnePieceDeckFormat.MainDeck,
    };

    public override int RankOf(CardBase card) => card is IHasCost cost ? cost.Cost : 0;

    public override IReadOnlyList<(string Name, Func<OnePieceDeckBuilder> Build)> TrialDecks { get; } =
    [
        ("Jewelry Bonney (ST-24)", () => OnePieceDeckFactory.JewelryBonney_ST24),
        ("Yamato (ST-28)", () => OnePieceDeckFactory.Yamato_ST28),
    ];

    /// <summary>Also the cards outside the Leader's colors: ArC's format has that limit only once it knows the Leader.</summary>
    public override List<string> Problems(DeckInfo deck)
    {
        var problems = base.Problems(deck);
        if(deck.LeadId is not { } leadId || !Contains(leadId) || CardOf(leadId) is not OnePieceLeaderCard leader) return problems;
        var colors = OnePieceDeckFormat.OutsideColorsOf(leader);
        var outside = deck.Cards.Where(card => Contains(card.Key) && colors.Includes(CardOf(card.Key))).Sum(card => card.Value);
        if(!colors.Count.Allows(outside)) problems.Add(new WholeDeckGroupOutOfRange(colors, outside).Description);
        return problems;
    }

    protected override IEnumerable<CardBase> CardsOf(OnePieceDeckBuilder deck) => deck.MainDeck.GetCards().Concat(deck.Dons.GetCards());
    protected override CardBase? LeadOf(OnePieceDeckBuilder deck) => deck.Leader;

    public override OnePieceDeckBuilder Build(DeckInfo deck)
    {
        var leader = deck.LeadId ?? throw new InvalidOperationException($"{deck.Name} has no Leader");
        var builder = OnePieceDeckBuilder.Create().SetLeader((OnePieceLeaderCard)Cards.Get(leader));
        foreach(var (cardId, count) in deck.Cards)
        {
            _ = Cards.Get(cardId) switch
            {
                OnePieceCharacterCard character => builder.AddCharacters(character, count),
                OnePieceActivatableCard activatable => builder.AddActivatable(activatable, count),
                OnePieceDonCard don => builder.AddDon(don, count),
                var other => throw new NotSupportedException($"{other.Name} can't be in {deck.Name}'s main or DON!! deck"),
            };
        }
        return builder;
    }

    private static IEnumerable<OnePieceColor> ColorsOf(CardBase card) => card switch
    {
        OnePieceUnitCard unit => unit.Colors,
        OnePieceActivatableCard activatable => activatable.Colors,
        _ => [],
    };
}
