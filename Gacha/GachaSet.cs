using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

/// <summary>
/// A booster set, read from a yaml file in <see cref="GachaConfig.SetsDirectory"/>. Every set is one box:
/// <see cref="PacksPerBox"/> packs of <see cref="CardsPerPack"/> cards, with the box's hits spread over its packs.
/// </summary>
public sealed class GachaSet
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int TicketCost { get; init; }
    public int PacksPerBox { get; init; }
    public int CardsPerPack { get; init; }
    public string BoxImage { get; init; } = string.Empty;
    /// <summary>The packs in the box use these in turn.</summary>
    public string[] PackImages { get; init; } = [];
    /// <summary>Rarity id -> guaranteed packs per box, <see cref="GachaConfig.DefaultBoxHits"/> when left out.</summary>
    public Dictionary<string, int>? Hits { get; init; }
    /// <summary>Card id (see <see cref="CardRegistry"/>) -> rarity id.</summary>
    public Dictionary<string, string> Cards { get; init; } = new();

    public IReadOnlyDictionary<string, int> BoxHits => Hits ?? GachaConfig.DefaultBoxHits;

    public List<string> GetCards(Rarity rarity) => Cards.Where(card => card.Value == rarity.Id).Select(card => card.Key).ToList();

    public string GetPackImage(int packIndex) => PackImages.Length == 0 ? string.Empty : PackImages[packIndex % PackImages.Length];
}

/// <summary>A set yaml file, <see cref="Set"/> is null when it couldn't be read.</summary>
public sealed record GachaSetFile(string Path, GachaSet? Set, string? Error);

public static class GachaSets
{
    public const string Extension = ".yaml";

    // Keys are the property names (Id, TicketCost, ...); an unknown key is an error, so a typo doesn't go unnoticed
    static readonly IDeserializer Yaml = new DeserializerBuilder()
        .WithNamingConvention(NullNamingConvention.Instance)
        .Build();

    public static List<GachaSetFile> LoadAll(string directory = GachaConfig.SetsDirectory)
    {
        if(!DirAccess.DirExistsAbsolute(directory)) return [];

        return DirAccess.GetFilesAt(directory)
            .Where(file => file.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
            .Order()
            .Select(file => Load(directory.PathJoin(file)))
            .ToList();
    }

    public static GachaSetFile Load(string path)
    {
        try
        {
            var yaml = Godot.FileAccess.GetFileAsString(path);
            var set = Yaml.Deserialize<GachaSet?>(yaml);
            return set is null ? new(path, null, "The file is empty") : new(path, set, null);
        }
        catch(YamlException exception)
        {
            return new(path, null, exception.Message);
        }
    }
}
