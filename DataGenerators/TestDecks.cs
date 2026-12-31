using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArC.CardGames.Setup;

/// <summary>A deck of a deck factory, named like its property there; <paramref name="Create"/> makes it with the name to save it under.</summary>
public sealed record TestDeck(DeckGame Game, string Name, Func<string, DeckInfo> Create)
{
    /// <summary>
    /// Puts the deck in the profile as <paramref name="name"/>, replacing the one of that name, with the cards it takes to
    /// play it. A deck of the same cards that's already there, under any name, is kept instead and returned.
    /// </summary>
    public DeckInfo? AddTo(Profile profile, string name)
    {
        var deck = Create(name);
        var decks = Game.DecksIn(profile);
        // Only Vanguard's cards have to be owned to play them
        if(Game.CountsOwned) profile.AddMissingCards(deck);

        if(decks.Find(deck.HasSameCards) is { } same) return same;
        var index = decks.FindIndex(other => other.Name == name);
        if(index < 0) decks.Add(deck);
        else decks[index] = deck;
        return null;
    }
}

/// <summary>
/// The decks to test with: every deck in the deck factories, so a deck added there is here too. New profiles don't get
/// them, only <see cref="PlayerProfiles.InitialDecks"/>.
/// </summary>
public static class TestDecks
{
    /// <summary>The games the main screen can play.</summary>
    public static IReadOnlyList<TestDeck> All(PlayerDecks decks) =>
    [
        ..From(decks.Vanguard, typeof(VanguardDeckFactory)),
        ..From(decks.YuGiOh, typeof(YuGiOhDeckFactory)),
        ..From(decks.Hololive, typeof(HololiveDeckFactory)),
        ..From(decks.WeissSchwarz, typeof(WeissSchwarzDeckFactory)),
        ..From(decks.OnePiece, typeof(OnePieceDeckFactory)),
    ];

    private static IEnumerable<TestDeck> From<TBuilder>(DeckGame<TBuilder> game, Type factory) where TBuilder : DeckBuilder
        => factory.GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(property => property.PropertyType == typeof(TBuilder))
            .Select(property => new TestDeck(game, property.Name, name => game.InfoOf(name, (TBuilder)property.GetValue(null)!)));
}
