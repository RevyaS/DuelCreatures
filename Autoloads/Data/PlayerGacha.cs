using System;
using System.Collections.Generic;
using Godot;

/// <summary>The gacha sets, and the profile's box of each: what <see cref="GachaService"/> rolls and opens, saved.</summary>
public sealed class PlayerGacha(PlayerProfiles profiles, CardPools pools)
{
    List<GachaSetFile>? setFiles;

    /// <summary>Every set yaml, read once.</summary>
    public IReadOnlyList<GachaSetFile> SetFiles => setFiles ??= GachaSets.LoadAll();

    /// <summary>Problems per set file. Without <paramref name="checkImages"/> missing images are left out, the game shows placeholders for them.</summary>
    public Dictionary<string, List<string>> ValidateSets(bool checkImages = true) => GachaSetValidator.ValidateAll(
        SetFiles,
        cardId => pools.Exists ? pools.Cards.Contains(cardId) : CardRegistry.Game.Contains(cardId),
        path => !checkImages || ResourceLoader.Exists(path));

    /// <summary>The set's box in the profile, rolling a new one (and saving it) when needed.</summary>
    public GachaBox BoxOf(GachaSet set)
    {
        var profile = profiles.Loaded;
        var existing = profile.GachaBoxes.GetValueOrDefault(set.Id);
        var box = GachaService.GetBox(profile, set, Random.Shared);
        if(box != existing) profiles.Save();
        return box;
    }

    /// <summary>Throws the set's box away for a new one.</summary>
    public void ResetBox(GachaSet set)
    {
        GachaService.ResetBox(profiles.Loaded, set, Random.Shared);
        profiles.Save();
    }

    public PackResult OpenPack(GachaSet set, int packIndex)
    {
        var result = GachaService.OpenPack(profiles.Loaded, set, packIndex);
        profiles.SaveAndNotify();
        return result;
    }
}
