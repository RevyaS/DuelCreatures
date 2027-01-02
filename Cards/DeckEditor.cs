using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Setup;

/// <summary>What an edit did, to tell the player: the deck changed, or why it couldn't.</summary>
public readonly record struct DeckEdit(bool Changed, string Message);

/// <summary>
/// Changes a deck of any game within the rules of building one (copies, owned cards, how much a section holds, which card
/// can lead); the deck may be unfinished (what it still needs: <see cref="DeckGame.Problems"/>). Shows nothing itself.
/// </summary>
public sealed class DeckEditor
{
    readonly DeckGame game;
    readonly Stack<DeckInfo> undo = [];
    DeckInfo saved;

    /// <summary>Edits a copy of <paramref name="deck"/>. Cards the game no longer has are taken out (<see cref="Missing"/>).</summary>
    public DeckEditor(DeckInfo deck, DeckGame game)
    {
        this.game = game;
        saved = deck.Clone();
        Deck = deck.Clone();
        Missing = Deck.GetAllCards().Keys.Where(id => !game.Contains(id)).ToList();
        foreach(var id in Missing) Deck.Cards.Remove(id);
        if(Deck.LeadId is { } lead && Missing.Contains(lead)) Deck.LeadId = null;
    }

    /// <summary>The deck as edited so far.</summary>
    public DeckInfo Deck { get; private set; }

    /// <summary>The ids of the cards the opened deck had that no longer exist.</summary>
    public IReadOnlyList<string> Missing { get; }

    /// <summary>Whether it differs from what was opened or last saved (<see cref="MarkSaved"/>).</summary>
    public bool Dirty => !Deck.HasSameContent(saved);
    public void MarkSaved() => saved = Deck.Clone();

    public bool CanUndo => undo.Count > 0;

    /// <summary>Takes the last change back; null when there is none.</summary>
    public DeckEdit? Undo()
    {
        if(!undo.TryPop(out var before)) return null;
        Deck = before;
        return new(true, "Undone");
    }

    /// <summary>Another copy into the deck; a card that can only lead leads.</summary>
    public DeckEdit? Add(string cardId)
    {
        if(OnlyLeads(cardId)) return SetLead(cardId);
        if(WhyNotAdd(cardId) is { } problem) return Refused(problem);
        Remember();
        PutIn(cardId);
        return Changed($"Added {NameOf(cardId)}");
    }

    /// <summary>As many copies as still fit.</summary>
    public DeckEdit? Fill(string cardId)
    {
        if(OnlyLeads(cardId)) return SetLead(cardId);
        if(WhyNotAdd(cardId) is { } problem) return Refused(problem);
        Remember();
        int added = 0;
        for(; WhyNotAdd(cardId) is null; added++) PutIn(cardId);
        return Changed($"Added {added} {NameOf(cardId)}");
    }

    /// <summary>A copy out of the deck (never the one that leads); null when it has none.</summary>
    public DeckEdit? Remove(string cardId)
    {
        if(!Deck.Cards.ContainsKey(cardId)) return null;
        Remember();
        TakeOut(cardId);
        return Changed($"Removed {NameOf(cardId)}");
    }

    /// <summary>Makes a card the one that leads, with a copy from the deck when no other is free; null when it already is.</summary>
    public DeckEdit? SetLead(string cardId)
    {
        if(Deck.LeadId == cardId) return null;
        if(!game.CanLead(game.CardOf(cardId))) return Refused(game.LeadRule);
        var fromDeck = WhyNoMoreCopies(cardId);
        if(fromDeck is not null && !Deck.Cards.ContainsKey(cardId)) return Refused(fromDeck);
        Remember();
        if(fromDeck is not null) TakeOut(cardId);
        Deck.LeadId = cardId;
        return Changed($"{NameOf(cardId)} is the {game.LeadName}");
    }

    /// <summary>Leaves the deck without the card that leads; null when it has none.</summary>
    public DeckEdit? RemoveLead()
    {
        if(Deck.LeadId is not { } lead) return null;
        Remember();
        Deck.LeadId = null;
        return Changed($"Removed {NameOf(lead)} as the {game.LeadName}");
    }

    /// <summary>Names the deck; null for no name, or the one it has.</summary>
    public DeckEdit? Rename(string name)
    {
        name = name.Trim();
        if(name.Length == 0 || name == Deck.Name) return null;
        Remember();
        Deck.Name = name;
        return Changed($"Renamed to {name}");
    }

    public bool CanAdd(string cardId) => OnlyLeads(cardId) ? CanLead(cardId) : WhyNotAdd(cardId) is null;

    /// <summary>Whether it can lead and doesn't yet.</summary>
    public bool CanLead(string cardId) => Deck.LeadId != cardId && game.CanLead(game.CardOf(cardId))
        && (Deck.Cards.ContainsKey(cardId) || WhyNoMoreCopies(cardId) is null);

    /// <summary>The most copies the deck may have of a card: what the rules allow and the player owns; null for any number.</summary>
    public int? MostCopies(string cardId)
    {
        int? limit = OnlyLeads(cardId) ? 1 : LimitOf(cardId);
        return game.Owned(cardId) is { } owned && (limit is null || owned < limit) ? owned : limit;
    }

    /// <summary>How many more copies of a card may go in by what the rules allow and the player owns, whether or not its section has room; null for any number.</summary>
    public int? CopiesLeft(string cardId)
    {
        int? allowed = OnlyLeads(cardId) ? 1 - Deck.GetCount(cardId) : LimitOf(cardId) - CountSharingLimit(cardId);
        var free = game.Owned(cardId) - Deck.GetCount(cardId);
        var left = allowed is null || free < allowed ? free : allowed;
        // A deck made before may have more than it should
        return left < 0 ? 0 : left;
    }

    private bool OnlyLeads(string cardId) => game.LeadSection is { } lead && game.SectionOf(game.CardOf(cardId)).IsSame(lead);

    // Why another copy can't go in the deck, null when it can
    private string? WhyNotAdd(string cardId)
    {
        if(WhyNoMoreCopies(cardId) is { } problem) return problem;
        var section = game.SectionOf(game.CardOf(cardId));
        return game.CountIn(Deck, section) >= section.Size.Max ? $"{section.Name} is full" : null;
    }

    private string? WhyNoMoreCopies(string cardId)
    {
        var name = NameOf(cardId);
        if(game.Owned(cardId) is { } owned && Deck.GetCount(cardId) >= owned)
        {
            return owned == 0 ? $"{name} is not owned" : $"All {owned} owned copies of {name} are in the deck";
        }
        return LimitOf(cardId) is { } limit && CountSharingLimit(cardId) >= limit ? $"At most {limit} copies of {name}" : null;
    }

    // Cards with the same name share the limit, but for those in a section without one (a leader)
    private int CountSharingLimit(string cardId)
    {
        var name = NameOf(cardId);
        return Deck.GetAllCards().Where(card => NameOf(card.Key) == name && game.SectionOf(game.CardOf(card.Key)).LimitsCopies).Sum(card => card.Value);
    }

    private int? LimitOf(string cardId)
    {
        var card = game.CardOf(cardId);
        if(!game.SectionOf(card).LimitsCopies) return null;
        var limit = DeckRule.CopyLimitOf(card, game.Format.CopyLimit);
        return limit == int.MaxValue ? null : limit;
    }

    private void PutIn(string cardId) => Deck.Cards[cardId] = Deck.Cards.GetValueOrDefault(cardId) + 1;

    private void TakeOut(string cardId)
    {
        if(--Deck.Cards[cardId] == 0) Deck.Cards.Remove(cardId);
    }

    private void Remember() => undo.Push(Deck.Clone());

    private string NameOf(string cardId) => game.CardOf(cardId).Name.ToString();

    private static DeckEdit Changed(string message) => new(true, message);
    private static DeckEdit Refused(string problem) => new(false, problem);
}
