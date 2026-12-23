using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Vanguard;

/// <summary>The profile's Vanguard decks: saving them, checking them, and picking one to play.</summary>
public sealed class PlayerDecks(PlayerProfiles profiles, CardPools pools)
{
    /// <summary>Saves the deck into the profile, as a new one without an index. Returns the deck's index in the profile.</summary>
    public int Save(DeckInfo deck, int? deckIndex)
    {
        var decks = profiles.Loaded.Decks;
        var index = deckIndex ?? decks.Count;
        if(deckIndex is null) decks.Add(deck);
        else decks[index] = deck;
        profiles.SaveAndNotify();
        return index;
    }

    /// <summary>What keeps the deck from being played: the deck rules, and cards the profile doesn't own. Empty when nothing does.</summary>
    public List<string> Validate(DeckInfo deck) => VanguardDeckRules.Validate(deck, pools.Cards, profiles.Current?.OwnedCards);

    public string Describe(DeckInfo deck) => Describe(deck, IsPlayable(deck));

    /// <summary>The profile's decks, or the trial decks when no profile is loaded.</summary>
    public IEnumerable<DeckChoice> Choices()
    {
        if(profiles.Current is not { } profile)
        {
            return PlayerProfiles.InitialDecks.Select(deck => new DeckChoice(deck.Name, () => deck.Deck, true));
        }
        if(!pools.Exists)
        {
            return profile.Decks.Select(deck => new DeckChoice($"{deck.Name} - no card pool generated", () => throw new InvalidOperationException("No card pool"), false));
        }
        return profile.Decks.Select(deck =>
        {
            var playable = IsPlayable(deck);
            return new DeckChoice(Describe(deck, playable), () => pools.Cards.BuildDeck(deck), playable);
        });
    }

    private bool IsPlayable(DeckInfo deck) => Validate(deck).Count == 0;

    private static string Describe(DeckInfo deck, bool playable)
        => $"{deck.Name} ({deck.Clan.DisplayName}) {deck.CardCount}/{VanguardDeckRules.DeckSize}{(playable ? string.Empty : " - incomplete")}";
}

/// <summary>A deck that can be picked to play, only built when the game starts.</summary>
public sealed record DeckChoice(string Label, Func<VanguardDeckBuilder> Build, bool Playable) : IDeckChoice;
