using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using DuelCreatures.Data;
using Godot;

/// <summary>A kind of card the deck builder counts and filters by, e.g. Grade 1; <paramref name="Most"/>: how many a deck may have, when it's limited.</summary>
public sealed record DeckCategory(string Name, Func<CardBase, bool> Includes, int? Most = null);

/// <summary>A value of a card to filter by, e.g. Lv4; <paramref name="Order"/> sorts them before their text.</summary>
public sealed record FilterValue(string Text, int Order = 0);

/// <summary>Something cards can be filtered by, e.g. their type; <paramref name="ValuesOf"/> gives a card's values, none when it has no such thing.</summary>
public sealed record DeckFilter(string Name, Func<CardBase, IEnumerable<FilterValue>> ValuesOf)
{
    /// <summary>Of the values, those that some of <paramref name="cards"/> have but not all: the ones worth filtering by.</summary>
    public IEnumerable<string> ValuesAmong(IReadOnlyCollection<CardBase> cards) => cards
        .SelectMany(card => ValuesOf(card).Distinct())
        .GroupBy(value => value)
        .Where(value => value.Count() < cards.Count)
        .Select(value => value.Key)
        .OrderBy(value => value.Order).ThenBy(value => value.Text, StringComparer.OrdinalIgnoreCase)
        .Select(value => value.Text);
}

/// <summary>A deck to start editing from: an empty one, or a copy of a trial deck. <paramref name="Icon"/>: see <see cref="DeckGame.IconOf"/>.</summary>
public sealed record NewDeck(string Label, Func<DeckInfo> Create, Texture2D? Icon = null);

/// <summary>
/// What building a deck of one game takes: its cards, the parts of its decks and how its cards are grouped. The rules come
/// from ArC's <see cref="DeckFormat"/>; a game adds only what ArC doesn't know (e.g. how its cards are grouped).
/// </summary>
public abstract class DeckGame
{
    /// <summary>The game's look; its id is also what the profile keeps the game's decks under.</summary>
    public abstract CardGameStyle Style { get; }
    public abstract DeckFormat Format { get; }

    /// <summary>The kinds of cards, in the order a deck is sorted. A card belongs to the first that includes it; later ones may overlap (e.g. triggers).</summary>
    public abstract IReadOnlyList<DeckCategory> Categories { get; }

    /// <summary>What else the cards can be filtered by, besides their category.</summary>
    public abstract IReadOnlyList<DeckFilter> Filters { get; }

    /// <summary>The section of the one card with a place of its own (Vanguard's starter, Hololive's Oshi); null when the game has none.</summary>
    public virtual DeckSection? LeadSection => null;
    /// <summary>What that card is called.</summary>
    public virtual string LeadName => "";
    /// <summary>Which cards it can be, in words.</summary>
    public virtual string LeadRule => "";
    public virtual bool CanLead(CardBase card) => false;

    /// <summary>The section a card goes in when it's added.</summary>
    public abstract DeckSection SectionOf(CardBase card);

    /// <summary>Orders the cards of one category, before their names.</summary>
    public virtual int RankOf(CardBase card) => 0;

    public abstract bool Contains(string cardId);
    public abstract CardBase CardOf(string cardId);

    /// <summary>The cards that may go in this deck.</summary>
    public abstract IEnumerable<string> PoolOf(DeckInfo deck);

    /// <summary>The copies the player has; null without a profile, when any card can be used.</summary>
    public abstract int? Owned(string cardId);

    /// <summary>The game's cards <paramref name="profile"/> owns (card id to copies), to read and add to.</summary>
    public virtual Dictionary<string, int> OwnedIn(Profile profile) => profile.CardsOf(Style.Id);

    /// <summary>Whether profiles have the trial decks as their own, to change (Vanguard); else they stay beside the profile's decks.</summary>
    public virtual bool ProfilesHoldTrialDecks => false;

    public abstract IEnumerable<NewDeck> NewDecks();

    /// <summary>
    /// A copy of each trial deck, to edit next to the profile's own decks; none when profiles have them as their own
    /// (<see cref="ProfilesHoldTrialDecks"/>).
    /// </summary>
    public virtual IEnumerable<NewDeck> TrialCopies() => [];

    /// <summary>What tells the deck apart at a glance wherever decks are listed (Vanguard's clan); null when the game has nothing like it.</summary>
    public virtual Texture2D? IconOf(DeckInfo deck) => null;

    /// <summary>The game's decks in the profile.</summary>
    public virtual List<DeckInfo> DecksIn(Profile profile)
    {
        if(!profile.GameDecks.TryGetValue(Style.Id, out var decks)) profile.GameDecks[Style.Id] = decks = [];
        return decks;
    }

    /// <summary>Why the deck can't be played, empty when it can.</summary>
    public virtual List<string> Problems(DeckInfo deck)
    {
        List<string> problems = [ ..Format.Check([ ..PartsOf(deck) ]).Select(problem => problem.Description) ];
        foreach(var (cardId, count) in deck.GetAllCards())
        {
            if(!Contains(cardId)) problems.Add($"{cardId} is not in the card pool");
            else if(Owned(cardId) is { } owned && count > owned) problems.Add($"{count} copies of {CardOf(cardId).CopyKey}, only {owned} owned");
        }
        return problems;
    }

    /// <summary>How many cards of the deck are in <paramref name="section"/>.</summary>
    public int CountIn(DeckInfo deck, DeckSection section) => PartsOf(deck).Where(part => part.Section.IsSame(section)).Sum(part => part.Cards.Count);

    /// <summary>Card ids as a deck lists them: by category, then rank, then name.</summary>
    public IEnumerable<string> Sort(IEnumerable<string> cardIds) => cardIds
        .Select(id => (Id: id, Card: CardOf(id)))
        .OrderBy(card => IndexOf(CategoryOf(card.Card)))
        .ThenBy(card => RankOf(card.Card))
        .ThenBy(card => card.Card.CopyKey, StringComparer.OrdinalIgnoreCase)
        .Select(card => card.Id);

    public DeckCategory CategoryOf(CardBase card) => Categories.FirstOrDefault(category => category.Includes(card))
        ?? throw new InvalidOperationException($"{GetType().Name} has no category for {card.Name}");

    private int IndexOf(DeckCategory category) => Categories.TakeWhile(other => !ReferenceEquals(other, category)).Count();

    private IEnumerable<DeckPart> PartsOf(DeckInfo deck)
    {
        if(LeadSection is { } lead) yield return new(lead, deck.LeadId is { } id && Contains(id) ? [ CardOf(id) ] : []);
        foreach(var (cardId, count) in deck.Cards.Where(card => Contains(card.Key)))
        {
            var card = CardOf(cardId);
            yield return new(SectionOf(card), Enumerable.Repeat(card, count).ToList());
        }
    }
}

/// <summary>A <see cref="DeckGame"/> that makes ArC's deck out of a saved one, to play it.</summary>
public abstract class DeckGame<TBuilder> : DeckGame where TBuilder : DeckBuilder
{
    /// <summary>The decks everyone can play, a fresh copy each time.</summary>
    public abstract IReadOnlyList<(string Name, Func<TBuilder> Build)> TrialDecks { get; }

    /// <summary>The icon of a trial deck, like <see cref="DeckGame.IconOf"/>.</summary>
    public virtual Texture2D? TrialIconOf(TBuilder deck) => null;

    /// <summary>The deck to play a game with; fails when it isn't playable (<see cref="DeckGame.Problems"/>).</summary>
    public abstract TBuilder Build(DeckInfo deck);

    /// <summary>The other way around: <paramref name="deck"/> as a profile saves it.</summary>
    public abstract DeckInfo InfoOf(string name, TBuilder deck);
}

/// <summary>A game whose cards all come from its ArC card factories. <paramref name="profile"/>: whose cards decks are built with; null for any card.</summary>
public abstract class FactoryDeckGame<TCard, TBuilder>(Func<Profile?>? profile, params Type[] cardFactories) : DeckGame<TBuilder>
    where TCard : CardBase
    where TBuilder : DeckBuilder
{
    protected FactoryCards<TCard> Cards { get; } = new(cardFactories);

    public override CardGameStyle Style => CardStyles.For<TCard>();
    public override bool Contains(string cardId) => Cards.Contains(cardId);
    public override CardBase CardOf(string cardId) => Cards.Get(cardId);
    public override IEnumerable<string> PoolOf(DeckInfo deck) => Cards.Ids;
    public override int? Owned(string cardId) => profile?.Invoke() is { } owner ? OwnedIn(owner).GetValueOrDefault(cardId) : null;

    /// <summary>Every card of <paramref name="deck"/> but the one with a place of its own.</summary>
    protected abstract IEnumerable<CardBase> CardsOf(TBuilder deck);
    protected virtual CardBase? LeadOf(TBuilder deck) => null;

    public override IEnumerable<NewDeck> TrialCopies() => TrialDecks
        .Select(trial => new NewDeck(trial.Name, () => InfoOf(trial.Name, trial.Build()), TrialIconOf(trial.Build())));

    public override IEnumerable<NewDeck> NewDecks() => TrialCopies()
        .Select(copy => copy with { Label = $"Copy of {copy.Label}" })
        .Prepend(new("Empty deck", () => new DeckInfo { Name = "New Deck" }));

    public override DeckInfo InfoOf(string name, TBuilder deck) => new()
    {
        Name = name,
        LeadId = LeadOf(deck) is { } lead ? Cards.IdOf(lead) : null,
        Cards = CardsOf(deck).GroupBy(Cards.IdOf).ToDictionary(copies => copies.Key, copies => copies.Count()),
    };
}
