using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>The gacha sets, and the profile's box of each: what <see cref="GachaService"/> rolls and opens, saved.</summary>
public sealed class PlayerGacha(PlayerProfiles profiles, CardPools pools, PlayerDecks decks)
{
    readonly Dictionary<GachaGame, List<GachaSetFile>> setFiles = new(ReferenceEqualityComparer.Instance);

    /// <summary>The gacha of <paramref name="game"/>'s cards; null when it has none.</summary>
    public GachaGame? Of(DeckGame game) => GachaGames.All.FirstOrDefault(gacha => gacha.Cards(decks) == game);

    /// <summary>Every set yaml of <paramref name="game"/>, read once.</summary>
    public IReadOnlyList<GachaSetFile> SetFilesOf(GachaGame game)
    {
        if(!setFiles.TryGetValue(game, out var files)) setFiles[game] = files = GachaSets.LoadAll(game);
        return files;
    }

    /// <summary>Problems per set file. Without <paramref name="checkImages"/> missing images are left out, the game shows placeholders for them.</summary>
    public Dictionary<string, List<string>> ValidateSets(GachaGame game, bool checkImages = true) => GachaSetValidator.ValidateAll(
        SetFilesOf(game),
        // Vanguard's cards need the generated card pool; ArC's own do to check against until then
        cardId => decks.CanBuild(game.Cards(decks)) ? game.Cards(decks).Contains(cardId) : CardRegistry.Game.Contains(cardId),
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
