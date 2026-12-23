using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using DuelCreatures.Data;

/// <summary>The sleeve the player picked for each game, kept in their profile.</summary>
public sealed class PlayerSleeves(PlayerProfiles profiles)
{
    /// <summary>
    /// The sleeve the player uses for <typeparamref name="TCard"/>'s game: their pick, while the game still offers it,
    /// else the game's default (also with no profile loaded).
    /// </summary>
    public SleeveInfo For<TCard>() where TCard : CardBase
    {
        var style = CardStyles.For<TCard>();
        var picked = profiles.Current?.Sleeves.GetValueOrDefault(style.Id);
        return style.SleeveChoices.FirstOrDefault(sleeve => sleeve.ResourcePath == picked) ?? style.DefaultSleeve!;
    }

    /// <summary>The sleeves of a board of <typeparamref name="TCard"/>'s game: the player's pick, and the game's default for the opponent.</summary>
    public BoardSleeves ForBoard<TCard>() where TCard : CardBase
        => new(For<TCard>(), CardStyles.For<TCard>().DefaultSleeve!, CardStyles.For<TCard>().SecondDeckSleeve);

    /// <summary>Makes <paramref name="sleeve"/> (one of the game's SleeveChoices) the player's sleeve for <typeparamref name="TCard"/>'s game, and saves the profile.</summary>
    public void Choose<TCard>(SleeveInfo sleeve) where TCard : CardBase
    {
        var style = CardStyles.For<TCard>();
        if(!style.SleeveChoices.Any(choice => choice.ResourcePath == sleeve.ResourcePath))
        {
            throw new ArgumentException($"{sleeve.ResourcePath} isn't one of {style.Id}'s sleeves ({style.ResourcePath})", nameof(sleeve));
        }
        profiles.Loaded.Sleeves[style.Id] = sleeve.ResourcePath;
        profiles.Save();
    }
}
