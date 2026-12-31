using System;
using System.Collections.Generic;
using System.Linq;
using MessagePack;

[MessagePackObject]
public class Profile
{
    [Key(0)]
    public string Name { get; set; } = null!;
    [Key(1)]
    public DateTime CreatedAt { get; set; }
    /// <summary>The Vanguard cards: card id (see <see cref="CardRegistry"/>) to the amount of copies owned. The other games' are in <see cref="GameCards"/>.</summary>
    [Key(2)]
    public Dictionary<string, int> OwnedCards { get; set; } = new();
    /// <summary>The Vanguard decks; the other games' are in <see cref="GameDecks"/>.</summary>
    [Key(3)]
    public List<DeckInfo> Decks { get; set; } = new();
    [Key(4)]
    public ProfileResources Resources { get; set; } = new();
    /// <summary>Set id to the box being pulled from.</summary>
    [Key(5)]
    public Dictionary<string, GachaBox> GachaBoxes { get; set; } = new();
    /// <summary>Game id (CardGameStyle.Id) to the resource path of the sleeve picked for that game.</summary>
    [Key(6)]
    public Dictionary<string, string> Sleeves { get; set; } = new();
    /// <summary>Game id (CardGameStyle.Id) to the player's decks of that game, for every game but Vanguard.</summary>
    [Key(7)]
    public Dictionary<string, List<DeckInfo>> GameDecks { get; set; } = new();
    /// <summary>Game id (CardGameStyle.Id) to the cards owned of that game (card id to copies), for every game but Vanguard.</summary>
    [Key(8)]
    public Dictionary<string, Dictionary<string, int>> GameCards { get; set; } = new();

    /// <summary>The copies owned over every game.</summary>
    [IgnoreMember]
    public int CardCount => OwnedCards.Values.Sum() + GameCards.Values.Sum(cards => cards.Values.Sum());

    /// <summary>The cards owned of a game other than Vanguard, to read and add to.</summary>
    public Dictionary<string, int> CardsOf(string gameId)
    {
        if(!GameCards.TryGetValue(gameId, out var cards)) GameCards[gameId] = cards = [];
        return cards;
    }

    public void AddCards(string cardId, int count = 1)
    {
        OwnedCards[cardId] = OwnedCards.GetValueOrDefault(cardId) + count;
    }

    public void AddCards(DeckInfo deck)
    {
        foreach(var (cardId, count) in deck.GetAllCards())
        {
            AddCards(cardId, count);
        }
    }

    /// <summary>Adds only the copies still missing to play <paramref name="deck"/>.</summary>
    public void AddMissingCards(DeckInfo deck)
    {
        foreach(var (cardId, count) in deck.GetAllCards())
        {
            OwnedCards[cardId] = Math.Max(OwnedCards.GetValueOrDefault(cardId), count);
        }
    }
}
