using System.Collections.Generic;
using System.Linq;
using Godot;

namespace DuelCreatures.Data;

/// <summary>
/// Where each image of a game's card art is, by file name alone: the folders under the art folder are only for people, so
/// they can be divided in any way and changed at any time. A file name may be used once in all of them.
/// </summary>
public sealed class CardArtIndex
{
    const string Extension = ".png";

    readonly Dictionary<string, string> paths = [];

    /// <summary>File names found in several folders, with every path; the first one is used.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Duplicates { get; }

    public CardArtIndex(IEnumerable<string> files)
    {
        // In order, so the same one of two duplicates is used on every device
        var byName = files.Where(file => file.EndsWith(Extension))
            .Order(System.StringComparer.Ordinal)
            .GroupBy(file => file.GetFile().GetBaseName())
            .ToList();
        foreach(var found in byName) paths[found.Key] = found.First();
        Duplicates = byName.Where(found => found.Count() > 1).ToDictionary(found => found.Key, found => (IReadOnlyList<string>)found.ToList());
    }

    /// <summary>The path of the image named <paramref name="fileName"/> (without extension); null when there is none.</summary>
    public string? Find(string fileName) => paths.GetValueOrDefault(fileName);

    /// <summary>
    /// The path of a card's art: the image with its number after its name (<paramref name="numberedName"/>), needed only by
    /// cards that share a name, or else the one with its name alone; null when there is neither.
    /// </summary>
    public string? Find(string name, string numberedName) => Find(numberedName) ?? Find(name);

    /// <summary>Everything in <paramref name="folder"/> and the folders in it, reporting file names used twice.</summary>
    public static CardArtIndex Of(string folder)
    {
        var index = new CardArtIndex(FilesIn(folder.TrimEnd('/')));
        foreach(var (name, files) in index.Duplicates)
        {
            GD.PushError($"Card art \"{name}\" is in several folders, only the first is shown: {string.Join(", ", files)}");
        }
        return index;
    }

    // ResourceLoader's listing also works in an exported game, where only the imported images are left
    private static IEnumerable<string> FilesIn(string folder)
    {
        foreach(var entry in ResourceLoader.ListDirectory(folder))
        {
            var path = $"{folder}/{entry.TrimEnd('/')}";
            if(entry.EndsWith('/'))
            {
                foreach(var file in FilesIn(path)) yield return file;
            }
            // An image moved outside Godot leaves its .import file behind, which is listed as if the image were there
            else if(!OS.HasFeature("editor") || FileAccess.FileExists(path)) yield return path;
        }
    }
}
