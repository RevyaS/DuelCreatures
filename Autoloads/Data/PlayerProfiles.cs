using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArC.CardGames.Vanguard;
using Godot;
using MessagePack;

/// <summary>The profile in use (none until one is created or loaded), and the slots profiles are saved in.</summary>
public sealed class PlayerProfiles(RevDataManager files)
{
    public static readonly SaveSlotLayout SlotLayout = new("user://Profiles", 5, "Profile");

    /// <summary>Every new profile owns these Vanguard decks, and the cards in them.</summary>
    public static IReadOnlyList<(string Name, VanguardDeckBuilder Deck)> InitialDecks =>
    [
        ("Royal Paladin Trial Deck", VanguardDeckFactory.RoyalPaladin_TD01),
        ("Kagero Trial Deck", VanguardDeckFactory.Kagero_TD02),
        ("Oracle Think Tank Trial Deck", VanguardDeckFactory.OTT_TD04),
        ("Nova Grappler Trial Deck", VanguardDeckFactory.NovaGrappler_TD03)
    ];

    // The other games with a board: every profile owns the cards of their trial decks
    static readonly IReadOnlyList<DeckGame> trialCardGames = [ new YuGiOhDecks(), new HololiveDecks(), new WeissSchwarzDecks(), new OnePieceDecks() ];

    /// <summary>Another profile is in use, or its decks, cards or tickets changed.</summary>
    public event Action? Changed;

    public Profile? Current { get; private set; }
    public SaveSlot? CurrentSlot { get; private set; }

    /// <summary>The profile in use, for what can't be done without one.</summary>
    public Profile Loaded => Current ?? throw new InvalidOperationException("No profile is loaded");

    public IReadOnlyList<SaveSlot> Slots() => files.GetSlots(SlotLayout);

    /// <summary>The profile saved in <paramref name="slot"/>, without using it.</summary>
    public Profile Read(SaveSlot slot) => files.Load<Profile>(slot.Path);

    /// <summary>Like <see cref="Read"/>, but null (and the reason in the console) when the slot's file is damaged.</summary>
    public Profile? TryRead(SaveSlot slot)
    {
        try
        {
            return Read(slot) ?? throw new MessagePackSerializationException("The file holds no profile");
        }
        catch(Exception e) when(e is MessagePackSerializationException or IOException)
        {
            GD.PushError($"The profile at {slot.Path} can't be read: {e}");
            return null;
        }
    }

    /// <summary>Creates a new profile in the slot, replacing whatever was there, and uses it.</summary>
    public void Create(SaveSlot slot, string name)
    {
        var profile = CreateInitial(name);
        files.Save(slot.Path, profile);
        Use(files.ResolveLayout(SlotLayout).GetSlot(slot.Index), profile);
    }

    public void Load(SaveSlot slot)
    {
        var profile = Read(slot);
        // Decks saved before decks had a clan
        foreach(var deck in profile.Decks.Where(deck => deck.ClanId is null && deck.LeadId is not null))
        {
            deck.Clan = CardRegistry.GetClan(deck.LeadId!);
        }
        GiveTrialCards(profile);
        Use(slot, profile);
    }

    /// <summary>Saves the profile in use, without raising <see cref="Changed"/>.</summary>
    public void Save()
    {
        if(CurrentSlot is null) throw new InvalidOperationException("No profile is loaded");
        files.Save(CurrentSlot.Path, Loaded);
    }

    /// <summary>Saves the profile in use and raises <see cref="Changed"/>.</summary>
    public void SaveAndNotify()
    {
        Save();
        Changed?.Invoke();
    }

    public void AddTickets(int amount)
    {
        Loaded.Resources.Tickets += amount;
        SaveAndNotify();
    }

    /// <summary>
    /// Gives the profile the cards of every game's trial decks, once per game. One saved before those games' cards had to be
    /// owned also gets what its decks already use, so that they stay playable.
    /// </summary>
    public static void GiveTrialCards(Profile profile)
    {
        foreach(var game in trialCardGames.Where(game => profile.GivenTrialCards.Add(game.Style.Id)))
        {
            var owned = game.OwnedIn(profile);
            foreach(var trial in game.TrialCopies()) trial.Create().AddTo(owned);
            foreach(var deck in game.DecksIn(profile)) deck.AddMissingTo(owned);
        }
    }

    /// <summary>A new profile: the initial decks, and the cards of every trial deck.</summary>
    public static Profile CreateInitial(string name)
    {
        var profile = new Profile
        {
            Name = name,
            CreatedAt = DateTime.Now,
            Decks = InitialDecks.Select(deck => DeckInfo.From(deck.Name, deck.Deck)).ToList()
        };
        profile.Decks.ForEach(deck => deck.AddTo(profile.OwnedCards));
        GiveTrialCards(profile);
        return profile;
    }

    private void Use(SaveSlot slot, Profile profile)
    {
        CurrentSlot = slot;
        Current = profile;
        Changed?.Invoke();
    }
}
