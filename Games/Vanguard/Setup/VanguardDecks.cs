using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using ArC.Common.Attributes;
using DuelCreatures.Data;
using Godot;

/// <summary>Vanguard's decks: cards of one clan the player owns, with the stats of the card pool, and a grade 0 starter.</summary>
public sealed class VanguardDecks(Func<CardCatalog> pool, Func<IReadOnlyDictionary<string, int>?> ownedCards) : DeckGame<VanguardDeckBuilder>
{
    const int StarterGrade = 0;
    const string ClanIconFolder = "res://Assets/Vanguard/Clans/";
    readonly Dictionary<string, VanguardCard> cards = [];

    CardCatalog Catalog => pool();

    public override CardGameStyle Style => CardStyles.For<VanguardCard>();
    public override DeckFormat Format => VanguardFormat.Premium.Deck;

    public override IReadOnlyList<DeckCategory> Categories { get; } =
    [
        ..Enumerable.Range(0, 5).Select(grade => new DeckCategory($"G{grade}", card => card is VanguardCard unit && unit.Grade == grade)),
        new("Triggers", VanguardDeckFormat.Triggers.Includes, VanguardDeckFormat.Triggers.Count.Max),
        new("Heal", VanguardDeckFormat.HealTriggers.Includes, VanguardDeckFormat.HealTriggers.Count.Max),
        new("Sentinels", VanguardDeckFormat.Sentinels.Includes, VanguardDeckFormat.Sentinels.Count.Max),
    ];

    public override DeckSection? LeadSection => VanguardDeckFormat.StartingVanguard;
    public override string LeadName => "starter";
    public override string LeadRule => $"Only a grade {StarterGrade} can be the starter";
    public override bool CanLead(CardBase card) => card is VanguardCard { Grade: StarterGrade };

    public override IReadOnlyList<DeckFilter> Filters { get; } =
    [
        new("Trigger", card => ((VanguardCard)card).Trigger is not VanguardTrigger.NONE and var trigger ? [ new(trigger.GetEnumName(), (int)trigger) ] : []),
        new("Power", card => [ new(((VanguardCard)card).Power.ToString(), ((VanguardCard)card).Power) ]),
        new("Shield", card => [ new(((VanguardCard)card).Guard.ToString(), ((VanguardCard)card).Guard) ]),
    ];

    public override DeckSection SectionOf(CardBase card) => card is VanguardGZoneCard ? VanguardDeckFormat.GZone : VanguardDeckFormat.MainDeck;

    public override bool Contains(string cardId) => Catalog.Contains(cardId);
    public override CardBase CardOf(string cardId) => cards.TryGetValue(cardId, out var card) ? card : cards[cardId] = Catalog.Create(cardId);
    public override IEnumerable<string> PoolOf(DeckInfo deck) => Catalog.GetCards(deck.Clan).Select(card => card.Id);

    public override bool ProfilesHoldTrialDecks => true;
    public override int? Owned(string cardId) => ownedCards()?.GetValueOrDefault(cardId);

    public override List<DeckInfo> DecksIn(Profile profile) => profile.Decks;
    public override Dictionary<string, int> OwnedIn(Profile profile) => profile.OwnedCards;

    public override IEnumerable<NewDeck> NewDecks() => CardRegistry.Game.Clans
        .Where(clan => Catalog.GetCards(clan).Any())
        .Select(clan => new NewDeck(clan.DisplayName, () => new DeckInfo { Name = $"{clan.DisplayName} Deck", Clan = clan }, IconOf(clan)));

    public override Texture2D? IconOf(DeckInfo deck) => IconOf(deck.Clan);
    public override Texture2D? TrialIconOf(VanguardDeckBuilder deck) => IconOf(CardRegistry.GetClan(CardRegistry.Game.GetId(deck.StartingVanguard)));

    /// <summary>The clan's emblem: the image named like its <see cref="Clan.Id"/>.</summary>
    public static Texture2D IconOf(Clan clan) => GD.Load<Texture2D>($"{ClanIconFolder}{clan.Id}.png")
        ?? throw new InvalidOperationException($"{clan} has no icon ({ClanIconFolder}{clan.Id}.png)");

    public override List<string> Problems(DeckInfo deck)
    {
        var problems = base.Problems(deck);
        problems.AddRange(deck.GetAllCards().Keys
            .Where(cardId => Contains(cardId) && CardRegistry.GetClan(cardId) != deck.Clan)
            .Select(cardId => $"{CardOf(cardId).Name} is not a {deck.Clan.DisplayName} card"));
        return problems;
    }

    public override IReadOnlyList<(string Name, Func<VanguardDeckBuilder> Build)> TrialDecks { get; } =
        PlayerProfiles.InitialDecks.Select(deck => (deck.Name, (Func<VanguardDeckBuilder>)(() => deck.Deck))).ToList();

    public override VanguardDeckBuilder Build(DeckInfo deck) => Catalog.BuildDeck(deck);
    public override DeckInfo InfoOf(string name, VanguardDeckBuilder deck) => DeckInfo.From(name, deck);
}
