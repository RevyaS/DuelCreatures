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

    /// <summary>Every new profile owns these decks, and the cards in them.</summary>
    public static IReadOnlyList<(string Name, VanguardDeckBuilder Deck)> InitialDecks =>
    [
        ("Royal Paladin Trial Deck", VanguardDeckFactory.RoyalPaladinTrialDeck),
        ("Kagero Trial Deck", VanguardDeckFactory.KageroTrialDeck),
        ("Oracle Think Tank Trial Deck", VanguardDeckFactory.OTTTrialDeck),
        ("Nova Grappler Trial Deck", VanguardDeckFactory.NovaGrapplerTrialDeck)
    ];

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
        foreach(var deck in profile.Decks.Where(deck => deck.ClanId is null && deck.FirstVanguardId is not null))
        {
            deck.Clan = CardRegistry.GetClan(deck.FirstVanguardId!);
        }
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

    private static Profile CreateInitial(string name)
    {
        var profile = new Profile
        {
            Name = name,
            CreatedAt = DateTime.Now,
            Decks = InitialDecks.Select(deck => DeckInfo.From(deck.Name, deck.Deck)).ToList()
        };
        profile.Decks.ForEach(profile.AddCards);
        return profile;
    }

    private void Use(SaveSlot slot, Profile profile)
    {
        CurrentSlot = slot;
        Current = profile;
        Changed?.Invoke();
    }
}
