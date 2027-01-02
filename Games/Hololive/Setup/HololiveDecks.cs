using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Setup;
using ArC.Common.Attributes;

/// <summary>Hololive's decks: an Oshi, a main deck of members and supports, and a cheer deck.</summary>
public sealed class HololiveDecks(Func<Profile?>? profile = null) : FactoryDeckGame<HololiveCard, HololiveDeckBuilder>(profile, typeof(HololiveCardsFactory))
{
    public override DeckFormat Format => HololiveDeckFormat.Standard;

    public override IReadOnlyList<DeckCategory> Categories { get; } =
    [
        new("Oshi", card => card is HololiveOshiCard),
        new("Debut", OfLevel(HololiveMemberLevel.DEBUT)),
        new("1st", OfLevel(HololiveMemberLevel.FIRST)),
        new("2nd", OfLevel(HololiveMemberLevel.SECOND)),
        new("Spot", OfLevel(HololiveMemberLevel.SPOT)),
        new("Supports", card => card is HololiveSupportCard),
        new("Cheers", card => card is CheerCard, HololiveDeckFormat.CheerDeck.Size.Max),
    ];

    public override DeckSection? LeadSection => HololiveDeckFormat.Oshi;
    public override string LeadName => "Oshi";
    public override string LeadRule => "Only an Oshi card can be the Oshi";
    public override bool CanLead(CardBase card) => card is HololiveOshiCard;

    public override IReadOnlyList<DeckFilter> Filters { get; } =
    [
        new("Color", card => card switch
        {
            HololiveUnitCard unit => unit.Colors.Select(color => new FilterValue(color.GetEnumName(), (int)color)),
            CheerCard cheer => [ new(cheer.Type.GetEnumName(), (int)cheer.Type) ],
            _ => [],
        }),
        new("Member", card => card is HololiveUnitCard unit ? [ new(unit.Member.GetEnumName()) ] : []),
        new("Tag", card => card is HololiveMemberCard member ? member.Tags.Select(tag => new FilterValue(tag.GetEnumName())) : []),
        new("Support", card => card is HololiveSupportCard support ? [ new(CardDetailsView.Words(support.Type)) ] : []),
    ];

    public override DeckSection SectionOf(CardBase card) => card switch
    {
        HololiveOshiCard => HololiveDeckFormat.Oshi,
        CheerCard => HololiveDeckFormat.CheerDeck,
        _ => HololiveDeckFormat.MainDeck,
    };

    public override IReadOnlyList<(string Name, Func<HololiveDeckBuilder> Build)> TrialDecks { get; } =
    [
        ("Todoroki Hajime (hSD05)", () => HololiveDeckFactory.TodorokiHajime_SD05),
        ("Tokino Sora (hSD01)", () => HololiveDeckFactory.TokinoSora_SD01),
        ("AZKi (hSD01)", () => HololiveDeckFactory.AZKi_SD01),
    ];

    protected override IEnumerable<CardBase> CardsOf(HololiveDeckBuilder deck) => deck.MainDeck.GetCards().Concat(deck.Cheers.GetCards());
    protected override CardBase? LeadOf(HololiveDeckBuilder deck) => deck.Oshi;

    public override HololiveDeckBuilder Build(DeckInfo deck)
    {
        var oshi = deck.LeadId ?? throw new InvalidOperationException($"{deck.Name} has no Oshi");
        var builder = HololiveDeckBuilder.Create().SetOshi((HololiveOshiCard)Cards.Get(oshi));
        foreach(var (cardId, count) in deck.Cards)
        {
            _ = Cards.Get(cardId) switch
            {
                HololiveMemberCard member => builder.AddMembers(member, count),
                HololiveSupportCard support => builder.AddSupports(support, count),
                CheerCard cheer => builder.AddCheers(cheer, count),
                var other => throw new NotSupportedException($"{other.Name} can't be in {deck.Name}'s main or cheer deck"),
            };
        }
        return builder;
    }

    private static Func<CardBase, bool> OfLevel(HololiveMemberLevel level) => card => card is HololiveMemberCard member && member.Level == level;
}
