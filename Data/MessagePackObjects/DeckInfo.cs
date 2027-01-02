using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Vanguard;
using MessagePack;

/// <summary>A deck of any game as card ids (its DeckGame knows the cards); the card that leads it is not part of <see cref="Cards"/>.</summary>
[MessagePackObject]
public class DeckInfo
{
    [Key(0)]
    public string Name { get; set; } = null!;
    /// <summary>The one card with a place of its own: Vanguard's starter, Hololive's Oshi. Null while the deck has none yet, and in games without one.</summary>
    [Key(1)]
    public string? LeadId { get; set; }
    [Key(2)]
    public Dictionary<string, int> Cards { get; set; } = new();
    /// <summary>Vanguard's decks only.</summary>
    [Key(3)]
    public string ClanId { get; set; } = null!;

    [IgnoreMember]
    public Clan Clan
    {
        get => new(ClanId);
        set => ClanId = value.Id;
    }

    [IgnoreMember]
    public int CardCount => Cards.Values.Sum() + (LeadId is null ? 0 : 1);

    /// <summary>The copies of every card, the one that leads included.</summary>
    public Dictionary<string, int> GetAllCards()
    {
        var all = new Dictionary<string, int>(Cards);
        if(LeadId is not null) all[LeadId] = all.GetValueOrDefault(LeadId) + 1;
        return all;
    }

    /// <summary>Adds every copy to <paramref name="owned"/>, on top of those already there.</summary>
    public void AddTo(Dictionary<string, int> owned)
    {
        foreach(var (cardId, count) in GetAllCards()) owned[cardId] = owned.GetValueOrDefault(cardId) + count;
    }

    /// <summary>Adds only the copies <paramref name="owned"/> still misses to play the deck.</summary>
    public void AddMissingTo(Dictionary<string, int> owned)
    {
        foreach(var (cardId, count) in GetAllCards()) owned[cardId] = Math.Max(owned.GetValueOrDefault(cardId), count);
    }

    public int GetCount(string cardId) => Cards.GetValueOrDefault(cardId) + (LeadId == cardId ? 1 : 0);

    public bool HasSameContent(DeckInfo other) => Name == other.Name && ClanId == other.ClanId && HasSameCards(other);

    /// <summary>The same copies of the same cards, led by the same one, whatever the decks are called.</summary>
    public bool HasSameCards(DeckInfo other) => LeadId == other.LeadId
        && Cards.Count == other.Cards.Count && Cards.All(card => other.Cards.GetValueOrDefault(card.Key) == card.Value);

    public DeckInfo Clone() => new()
    {
        Name = Name,
        LeadId = LeadId,
        Cards = new(Cards),
        ClanId = ClanId
    };

    public static DeckInfo From(string name, VanguardDeckBuilder deck)
    {
        string firstVanguardId = CardRegistry.Game.GetId(deck.StartingVanguard);
        return new()
        {
            Name = name,
            LeadId = firstVanguardId,
            ClanId = CardRegistry.GetClan(firstVanguardId).Id,
            Cards = deck.MainDeck.GetCards()
                .GroupBy(CardRegistry.Game.GetId)
                .ToDictionary(group => group.Key, group => group.Count())
        };
    }
}
