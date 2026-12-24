using System.Collections.Generic;
using System.Linq;

/// <summary>What an edit did, to tell the player: the deck changed, or why it couldn't.</summary>
public readonly record struct DeckEdit(bool Changed, string Message);

/// <summary>
/// Changes a deck within the rules of building one (copies, owned cards, deck size, the starter's grade); the deck may
/// be unfinished (what it still needs to be playable: <see cref="VanguardDeckRules.Validate"/>). Shows nothing itself.
/// </summary>
public sealed class VanguardDeckEditor(DeckInfo deck, CardCatalog catalog, IReadOnlyDictionary<string, int> ownedCards)
{
    /// <summary>The deck as edited so far.</summary>
    public DeckInfo Deck => deck;

    /// <summary>Whether it changed since it was opened or saved (<see cref="MarkSaved"/>).</summary>
    public bool Dirty { get; private set; }

    public void MarkSaved() => Dirty = false;

    /// <summary>Another copy into the deck.</summary>
    public DeckEdit Add(string cardId)
    {
        if(WhyNotAdd(cardId) is { } problem) return Refused(problem);
        deck.Cards[cardId] = deck.Cards.GetValueOrDefault(cardId) + 1;
        return Changed($"Added {NameOf(cardId)}");
    }

    /// <summary>A copy out of the deck (never the starter); null when it has none.</summary>
    public DeckEdit? Remove(string cardId)
    {
        if(!deck.Cards.ContainsKey(cardId)) return null;
        TakeOut(cardId);
        return Changed($"Removed {NameOf(cardId)}");
    }

    /// <summary>Makes a card the starter, with a copy from the deck when no other is free; null when it already is.</summary>
    public DeckEdit? SetStarter(string cardId)
    {
        if(deck.FirstVanguardId == cardId) return null;
        if(catalog.GetData(cardId).Grade != VanguardDeckRules.StarterGrade) return Refused($"Only a grade {VanguardDeckRules.StarterGrade} can be the starter");
        if(WhyNotAdd(cardId, countsTowardDeckSize: false) is { } problem)
        {
            if(!deck.Cards.ContainsKey(cardId)) return Refused(problem);
            TakeOut(cardId);
        }
        deck.FirstVanguardId = cardId;
        return Changed($"{NameOf(cardId)} is the starter");
    }

    /// <summary>Leaves the deck without a starter; null when it has none.</summary>
    public DeckEdit? RemoveStarter()
    {
        if(deck.FirstVanguardId is not { } starter) return null;
        deck.FirstVanguardId = null;
        return Changed($"Removed {NameOf(starter)} as the starter");
    }

    /// <summary>Names the deck; null for no name, or the one it has.</summary>
    public DeckEdit? Rename(string name)
    {
        name = name.Trim();
        if(name.Length == 0 || name == deck.Name) return null;
        deck.Name = name;
        return Changed($"Renamed to {name}");
    }

    public bool CanAdd(string cardId) => WhyNotAdd(cardId) is null;

    // Why another copy can't go in the deck, null when it can
    private string? WhyNotAdd(string cardId, bool countsTowardDeckSize = true)
    {
        var name = NameOf(cardId);
        int inDeck = deck.GetCount(cardId);
        int owned = ownedCards.GetValueOrDefault(cardId);

        if(inDeck >= owned) return owned == 0 ? $"{name} is not owned" : $"All {owned} owned copies of {name} are in the deck";
        if(inDeck >= VanguardDeckRules.MaxCopies) return $"At most {VanguardDeckRules.MaxCopies} copies of {name}";
        // Leaves room for the starter when there is none yet
        int deckSpace = VanguardDeckRules.DeckSize - (deck.FirstVanguardId is null ? 1 : 0);
        return countsTowardDeckSize && deck.Cards.Values.Sum() >= deckSpace ? "The deck is full" : null;
    }

    private void TakeOut(string cardId)
    {
        if(--deck.Cards[cardId] == 0) deck.Cards.Remove(cardId);
    }

    private string NameOf(string cardId) => catalog.GetData(cardId).Name;

    private DeckEdit Changed(string message)
    {
        Dirty = true;
        return new(true, message);
    }

    private static DeckEdit Refused(string problem) => new(false, problem);
}
