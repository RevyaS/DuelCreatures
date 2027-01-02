using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.LuckAndLogic;
using ArC.CardGames.Setup;
using ArC.Common.Attributes;

/// <summary>Luck &amp; Logic's decks: a main deck with its paradoxes, a gate deck and, when the player wants one, a My Logicalist.</summary>
public sealed class LuckAndLogicDecks(Func<Profile?>? profile = null) : FactoryDeckGame<LuckAndLogicCard, LuckAndLogicDeckBuilder>(profile, typeof(BloomLogicCards), typeof(AngelLogicCards))
{
    /// <summary>ArC's format with its limit on every gate number there is: ArC adds it only for the gates of the deck it checks.</summary>
    public override DeckFormat Format => field ??= LuckAndLogicDeckFormat.Standard with
    {
        Groups = [ ..Cards.Ids.Select(Cards.Get).OfType<LuckAndLogicGateCard>().Select(gate => gate.GateNumber).Distinct().Order().Select(LuckAndLogicDeckFormat.GatesOfNumber) ],
    };

    public override IReadOnlyList<DeckCategory> Categories { get; } =
    [
        new("My Logicalist", card => card is LuckAndLogicMyLogicalistCard),
        new("Logicalists", card => card is LuckAndLogicLogicalistCard),
        new("Foreigners", card => card is LuckAndLogicForeignerCard),
        new("Tranceunions", card => card is LuckAndLogicTranceunionCard),
        new("Tactics", card => card is LuckAndLogicTacticsCard),
        new("Paradoxes", LuckAndLogicDeckFormat.Paradox.Includes, LuckAndLogicDeckFormat.Paradox.Count.Max),
        new("Gates", card => card is LuckAndLogicGateCard, LuckAndLogicDeckFormat.GateDeck.Size.Max),
    ];

    public override DeckSection? LeadSection => LuckAndLogicDeckFormat.MyLogicalist;
    public override string LeadName => "My Logicalist";
    public override string LeadRule => "Only a My Logicalist card can be the My Logicalist";
    public override bool CanLead(CardBase card) => card is LuckAndLogicMyLogicalistCard;

    public override IReadOnlyList<DeckFilter> Filters { get; } =
    [
        new("Level", card => card is LuckAndLogicMemberCard member ? [ new($"Lv{member.Level}", member.Level) ] : []),
        new("Color", card => card is LuckAndLogicMainCard main ? [ new(main.Color.GetEnumName(), (int)main.Color) ] : []),
        new("Character", card => card is IHasCharacter named ? [ new(named.Character.GetEnumName()) ] : []),
        new("Trait", card => card is LuckAndLogicMemberCard member ? member.Traits.Select(trait => new FilterValue(trait.GetEnumName())) : []),
        new("World", card => [ new(((LuckAndLogicCard)card).World.GetEnumName()) ]),
    ];

    public override DeckSection SectionOf(CardBase card) => card switch
    {
        LuckAndLogicMyLogicalistCard => LuckAndLogicDeckFormat.MyLogicalist,
        LuckAndLogicGateCard => LuckAndLogicDeckFormat.GateDeck,
        _ => LuckAndLogicDeckFormat.MainDeck,
    };

    public override int RankOf(CardBase card) => card switch
    {
        LuckAndLogicMainCard main => main.Level,
        LuckAndLogicGateCard gate => gate.GateNumber,
        _ => 0,
    };

    public override IReadOnlyList<(string Name, Func<LuckAndLogicDeckBuilder> Build)> TrialDecks { get; } =
    [
        ("Bloom Logic (HTD01)", () => LuckAndLogicDeckFactory.BloomLogic_HTD01),
        ("Angel Logic (HTD02)", () => LuckAndLogicDeckFactory.AngelLogic_HTD02),
    ];

    protected override IEnumerable<CardBase> CardsOf(LuckAndLogicDeckBuilder deck) => deck.MainDeck.GetCards().Concat(deck.Gates.GetCards());
    protected override CardBase? LeadOf(LuckAndLogicDeckBuilder deck) => deck.HasMyLogicalist ? deck.MyLogicalist : null;

    public override LuckAndLogicDeckBuilder Build(DeckInfo deck)
    {
        var builder = LuckAndLogicDeckBuilder.Create();
        if(deck.LeadId is { } myLogicalist) builder.SetMyLogicalist((LuckAndLogicMyLogicalistCard)Cards.Get(myLogicalist));
        foreach(var (cardId, count) in deck.Cards)
        {
            _ = Cards.Get(cardId) switch
            {
                LuckAndLogicMainCard main => builder.AddCard(main, count),
                LuckAndLogicGateCard gate => builder.AddGate(gate, count),
                var other => throw new NotSupportedException($"{other.Name} can't be in {deck.Name}'s main or gate deck"),
            };
        }
        return builder;
    }
}
