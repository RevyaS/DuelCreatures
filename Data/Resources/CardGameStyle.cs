using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

namespace DuelCreatures.Data;

/// <summary>
/// How one card game's cards look, in one resource to edit in the inspector (e.g. Games/Vanguard/VanguardStyle.tres):
/// the scene a card is shown with in game, the folder its art is in, its default sleeve and the sleeves a player may
/// pick from. CardStyles finds a card's style from the card's type.
/// </summary>
[GlobalClass]
[Tool]
public partial class CardGameStyle : Resource
{
    /// <summary>The game's key in a profile (the player's sleeve per game). Keep it once players have profiles.</summary>
    [Export] public string Id { get; set; } = string.Empty;

    /// <summary>The scene a card is shown with in game (its root a Card, e.g. with stats on it); none: the base card, art only.</summary>
    [Export] public PackedScene? CardScene { get; set; }

    /// <summary>The scene a card's details are shown with (its root a CardDetailsView): the one on the game's board, also used by the deck builder.</summary>
    [Export] public PackedScene? CardDetailsScene { get; set; }

    /// <summary>
    /// The folder holding the game's card art, one image per card: its name (with its number in
    /// Hololive and One Piece, and in Vanguard for a V card named like an original) without spaces and punctuation, as a .png. It may be divided into folders in any way (<see cref="CardArtIndex"/>).
    /// </summary>
    [Export(PropertyHint.Dir)] public string ArtFolder { get; set { field = value; art = null; } } = "res://Assets/Cards";

    /// <summary>The sleeve a player has until they pick one, and the opponent's.</summary>
    [Export] public SleeveInfo? DefaultSleeve { get; set; }

    /// <summary>
    /// The sleeve of a game's second deck (Hololive's cheer deck), for both players; none: the game has one deck. The
    /// board view names the zones holding that deck's cards (BoardView.SecondDeckZones).
    /// </summary>
    [Export] public SleeveInfo? SecondDeckSleeve { get; set; }

    /// <summary>The other sleeves a player may pick for this game.</summary>
    [Export] public Godot.Collections.Array<SleeveInfo> Sleeves { get; set; } = [];

    public IReadOnlyList<SleeveInfo> SleeveChoices => new[] { DefaultSleeve }.Concat(Sleeves)
        .OfType<SleeveInfo>()
        .DistinctBy(sleeve => sleeve.ResourcePath)
        .ToList();

    /// <summary>
    /// The number a card's art may have after its name, in a game where ArC has different cards with the same copy key
    /// (Vanguard); none: the copy key alone tells the art apart. Given by CardStyles.Register.
    /// </summary>
    public Func<CardBase, ArtNumber>? NumberOf { get; set; }

    // Read when the first card is shown
    CardArtIndex? art;
    readonly HashSet<string> missingArtWarned = [];

    /// <summary>
    /// The art of <paramref name="card"/>, or null (with a warning once per card) while the game's
    /// art isn't all in the project yet.
    /// </summary>
    public Texture2D? ArtOf(CardBase card)
    {
        var file = ArtFileName(card.CopyKey);
        art ??= CardArtIndex.Of(ArtFolder);
        var path = art.Find(file);
        if(NumberOf?.Invoke(card) is { } number)
        {
            var numbered = file + ArtFileName(number.CardNumber);
            path = art.Find(file, numbered);
            if(number.IsNeeded)
            {
                // The name alone is another card's art: it's shown until this card has its own, but not silently
                if(path is not null && art.Find(numbered) is null && missingArtWarned.Add(numbered))
                {
                    GD.PushWarning($"No card art for \"{card.CopyKey}\" {number.CardNumber} ({numbered}.png in {ArtFolder} or a folder in it); it is shown with the art of another card with its name");
                }
                file = numbered;
            }
        }
        // Load would log an error for every card node and every flight
        if(path is not null && ResourceLoader.Exists(path)) return ResourceLoader.Load<Texture2D>(path);
        if(missingArtWarned.Add(file)) GD.PushWarning($"No card art for \"{card.CopyKey}\" ({file}.png in {ArtFolder} or a folder in it); the card is shown without it");
        return null;
    }

    /// <summary>The art's file name for a card's copy key, without spaces and punctuation ("Blaster Blade" -> "BlasterBlade").</summary>
    public static string ArtFileName(string copyKey) => copyKey.Replace(" ", "")
        .Replace(",", "")
        .Replace(".", "")
        .Replace("&", "")
        .Replace("-", "")
        .Replace("\"", "")
        .Replace("/", "")
        .Replace("'", "");
}
