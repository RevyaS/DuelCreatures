using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Setup;
using Godot;

/// <summary>The profile's decks of every game: saving them, checking them, and picking one to play.</summary>
public sealed class PlayerDecks(PlayerProfiles profiles, CardPools pools)
{
    public VanguardDecks Vanguard { get; } = new(() => pools.Cards, () => profiles.Current?.OwnedCards);
    public YuGiOhDecks YuGiOh { get; } = new(() => profiles.Current);
    public HololiveDecks Hololive { get; } = new(() => profiles.Current);
    public WeissSchwarzDecks WeissSchwarz { get; } = new(() => profiles.Current);
    public OnePieceDecks OnePiece { get; } = new(() => profiles.Current);
    public LuckAndLogicDecks LuckAndLogic { get; } = new(() => profiles.Current);
    public NivelArenaDecks NivelArena { get; } = new(() => profiles.Current);

    /// <summary>The loaded profile's decks of <paramref name="game"/>.</summary>
    public IReadOnlyList<DeckInfo> Of(DeckGame game) => game.DecksIn(profiles.Loaded);

    /// <summary>Saves the deck into the profile, as a new one without an index. Returns the deck's index in the profile.</summary>
    public int Save(DeckGame game, DeckInfo deck, int? deckIndex)
    {
        var decks = game.DecksIn(profiles.Loaded);
        var index = deckIndex ?? decks.Count;
        if(deckIndex is null) decks.Add(deck);
        else decks[index] = deck;
        profiles.SaveAndNotify();
        return index;
    }

    public string Describe(DeckGame game, DeckInfo deck) => Describe(game, deck, IsPlayable(game, deck));

    /// <summary>
    /// The decks that can be picked to play: the trial decks, unless they are among the profile's own, then the profile's.
    /// </summary>
    public IEnumerable<DeckChoice<TBuilder>> Choices<TBuilder>(DeckGame<TBuilder> game) where TBuilder : DeckBuilder
    {
        if(profiles.Current is null || !game.ProfilesHoldTrialDecks)
        {
            foreach(var (name, build) in game.TrialDecks) yield return new(name, build, Icon: game.TrialIconOf(build()));
        }
        if(profiles.Current is not { } profile) yield break;
        foreach(var deck in game.DecksIn(profile))
        {
            if(!CanBuild(game))
            {
                yield return new($"{deck.Name} - no card pool generated", () => throw new InvalidOperationException("No card pool"), false, game.IconOf(deck));
                continue;
            }
            var playable = IsPlayable(game, deck);
            yield return new(Describe(game, deck, playable), () => game.Build(deck), playable, game.IconOf(deck));
        }
    }

    /// <summary>Whether the game's cards are there to build with: Vanguard's need the generated card pool.</summary>
    public bool CanBuild(DeckGame game) => game is not VanguardDecks || pools.Exists;

    private static bool IsPlayable(DeckGame game, DeckInfo deck) => game.Problems(deck).Count == 0;

    private static string Describe(DeckGame game, DeckInfo deck, bool playable)
    {
        var clan = deck.ClanId is null ? "" : $" ({deck.Clan.DisplayName})";
        return $"{deck.Name}{clan} - {deck.CardCount} cards{(playable ? "" : ", incomplete")}";
    }
}

/// <summary>A deck that can be picked to play, only built when the game starts: a fresh copy each time.</summary>
public sealed record DeckChoice<TBuilder>(string Label, Func<TBuilder> Build, bool Playable = true, Texture2D? Icon = null) where TBuilder : DeckBuilder;
