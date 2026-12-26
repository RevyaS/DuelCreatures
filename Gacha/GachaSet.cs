using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

/// <summary>
/// A booster set, read from a yaml file in its game's <see cref="GachaGame.SetsDirectory"/>. Every set is one box:
/// <see cref="PacksPerBox"/> packs of <see cref="CardsPerPack"/> cards, with the box's hits spread over its packs.
/// </summary>
public sealed class GachaSet
{
    /// <summary>Set as the file is read, from the folder it's in.</summary>
    [YamlIgnore] public GachaGame Game { get; set; } = null!;

    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int TicketCost { get; init; }
    public int PacksPerBox { get; init; }
    public int CardsPerPack { get; init; }
    public string BoxImage { get; init; } = string.Empty;
    /// <summary>The packs in the box use these in turn.</summary>
    public string[] PackImages { get; init; } = [];
    /// <summary>Rarity id -> guaranteed packs per box, <see cref="GachaGame.DefaultBoxHits"/> when left out.</summary>
    public Dictionary<string, int>? Hits { get; init; }
    /// <summary>Card id (as <see cref="DeckGame.CardOf"/> takes it) -> rarity id.</summary>
    public Dictionary<string, string> Cards { get; init; } = new();

    /// <summary>The cards that come more often than the set's others of their rarity.</summary>
    public string[] Featured { get; init; } = [];
    /// <summary>The chance that a card of a rarity with featured cards is one of them.</summary>
    public float FeaturedChance { get; init; } = 0.5f;

    /// <summary>The card that comes on top of the box's last pack; none when left out.</summary>
    public string? BoxPrize { get; init; }

    public IReadOnlyDictionary<string, int> BoxHits => Hits ?? Game.DefaultBoxHits;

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

    public static List<GachaSetFile> LoadAll(GachaGame game)
    {
        var directory = game.SetsDirectory;
        if(!DirAccess.DirExistsAbsolute(directory)) return [];

        return DirAccess.GetFilesAt(directory)
            .Where(file => file.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
            .Order()
            .Select(file => Load(game, directory.PathJoin(file)))
            .ToList();
    }

    public static GachaSetFile Load(GachaGame game, string path)
    {
        try
        {
            var yaml = Godot.FileAccess.GetFileAsString(path);
            var set = Yaml.Deserialize<GachaSet?>(yaml);
            if(set is null) return new(path, null, "The file is empty");
            set.Game = game;
            return new(path, set, null);
        }
        catch(YamlException exception)
        {
            return new(path, null, exception.Message);
        }
    }
}
