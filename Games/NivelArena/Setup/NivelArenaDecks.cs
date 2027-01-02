using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.NivelArena;
using ArC.CardGames.Setup;
using ArC.Common.Attributes;

/// <summary>Nivel Arena's decks: a leader, and a main deck of the cards its Vow allows.</summary>
public sealed class NivelArenaDecks(Func<Profile?>? profile = null) : FactoryDeckGame<NivelArenaCard, NivelArenaDeckBuilder>(profile, typeof(HereticCards), typeof(MadeForYouCards))
{
    public override DeckFormat Format => NivelArenaDeckFormat.Standard;

    public override IReadOnlyList<DeckCategory> Categories { get; } =
    [
        new("Leaders", card => card is NivelArenaLeaderCard),
        new("Units", card => card is NivelArenaUnitCard),
        new("Items", card => card is NivelArenaItemCard),
        new("Skills", card => card is NivelArenaSkillCard),
        new("Triggers", NivelArenaDeckFormat.Trigger.Includes, NivelArenaDeckFormat.Trigger.Count.Max),
    ];

    public override DeckSection? LeadSection => NivelArenaDeckFormat.Leader;
    public override string LeadName => "Leader";
    public override string LeadRule => "Only a leader card can be the Leader";
    public override bool CanLead(CardBase card) => card is NivelArenaLeaderCard;

    public override IReadOnlyList<DeckFilter> Filters { get; } =
    [
        new("Cost", card => card is NivelArenaMainCard main ? [ new($"Cost {main.Cost}", main.Cost) ] : []),
        new("Attribute", card => [ new(((NivelArenaCard)card).Attribute.GetEnumName()) ]),
        new("Affiliation", card => card switch
        {
            NivelArenaLeaderCard leader => [ new(leader.Affiliation.GetEnumName()) ],
            NivelArenaUnitCard unit => [ new(unit.Affiliation.GetEnumName()) ],
            _ => [],
        }),
    ];

    public override DeckSection SectionOf(CardBase card) => card is NivelArenaLeaderCard ? NivelArenaDeckFormat.Leader : NivelArenaDeckFormat.MainDeck;

    public override int RankOf(CardBase card) => card is NivelArenaMainCard main ? main.Cost : 0;

    public override IReadOnlyList<(string Name, Func<NivelArenaDeckBuilder> Build)> TrialDecks { get; } =
    [
        ("Heretic (ST03)", () => NivelArenaDeckFactory.Heretic_ST03),
        ("Made for You (ST05)", () => NivelArenaDeckFactory.MadeForYou_ST05),
    ];

    /// <summary>Also the cards outside the leader's Vow: ArC's format has that limit only once it knows the leader.</summary>
    public override List<string> Problems(DeckInfo deck)
    {
        var problems = base.Problems(deck);
        if(deck.LeadId is not { } leadId || !Contains(leadId) || CardOf(leadId) is not NivelArenaLeaderCard leader) return problems;
        var vow = NivelArenaDeckFormat.NothingOutsideTheVowOf(leader);
        var outside = deck.Cards.Where(card => Contains(card.Key) && vow.Includes(CardOf(card.Key))).Sum(card => card.Value);
        if(!vow.Count.Allows(outside)) problems.Add(new WholeDeckGroupOutOfRange(vow, outside).Description);
        return problems;
    }

    protected override IEnumerable<CardBase> CardsOf(NivelArenaDeckBuilder deck) => deck.MainDeck.GetCards();
    protected override CardBase? LeadOf(NivelArenaDeckBuilder deck) => deck.Leader;

    public override NivelArenaDeckBuilder Build(DeckInfo deck)
    {
        var builder = NivelArenaDeckBuilder.Create();
        if(deck.LeadId is { } leader) builder.SetLeader((NivelArenaLeaderCard)Cards.Get(leader));
        foreach(var (cardId, count) in deck.Cards) builder.AddCard((NivelArenaMainCard)Cards.Get(cardId), count);
        return builder;
    }
}
