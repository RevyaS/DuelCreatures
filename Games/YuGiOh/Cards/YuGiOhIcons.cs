using System;
using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>The pictures (res:// paths) of what YuGiOh prints as one: Attributes, a spell's or trap's kind and property, Level and Rank stars.</summary>
public static class YuGiOhIcons
{
    const string Folder = "res://Assets/YuGiOh/";

    public const string Level = Folder + "Monster/Star.svg";
    public const string Rank = Folder + "Monster/RankStar.svg";

    static readonly HashSet<string> missing = [];

    /// <summary>A monster's Attribute, or that the card is a spell or a trap; null while its picture is missing.</summary>
    public static string? AttributeOf(CardBase card) => card switch
    {
        YuGiOhMonsterCard monster => Found($"Attributes/{monster.Attribute}-JP.svg"),
        YuGiOhSpellCard => Found("Attributes/SPELL-JP.svg"),
        YuGiOhTrapCard => Found("Attributes/TRAP-JP.svg"),
        _ => null,
    };

    /// <summary>A spell's or trap's property (Quick-Play, Counter…); null for a Normal one and for a monster.</summary>
    public static string? PropertyOf(CardBase card) => card switch
    {
        YuGiOhSpellCard spell => spell.Property switch
        {
            SpellProperty.NORMAL => null,
            SpellProperty.CONTINUOUS => Found("Properties/Continuous.svg"),
            SpellProperty.EQUIP => Found("Properties/Equip.svg"),
            SpellProperty.FIELD => Found("Properties/Field.svg"),
            SpellProperty.QUICK_PLAY => Found("Properties/Quick-Play.svg"),
            SpellProperty.RITUAL => Found("Properties/Ritual.svg"),
            _ => throw new NotSupportedException($"No icon for {spell.Property} spells"),
        },
        YuGiOhTrapCard trap => trap.Property switch
        {
            TrapProperty.NORMAL => null,
            TrapProperty.CONTINUOUS => Found("Properties/Continuous.svg"),
            TrapProperty.COUNTER_TRAP => Found("Properties/Counter.svg"),
            _ => throw new NotSupportedException($"No icon for {trap.Property} traps"),
        },
        _ => null,
    };

    /// <summary>The star of a monster's Rank or Level; null for a card with neither.</summary>
    public static string? StarOf(CardBase card) => card switch
    {
        YuGiOhXYZMonsterCard => Rank,
        YuGiOhNormalMonsterCard => Level,
        _ => null,
    };

    /// <summary>The picture at <paramref name="path"/>; null for none.</summary>
    public static Texture2D? Load(string? path) => path is null ? null : ResourceLoader.Load<Texture2D>(path);

    // Without its file the card goes without that picture, reported once
    private static string? Found(string file)
    {
        var path = Folder + file;
        if(ResourceLoader.Exists(path)) return path;
        if(missing.Add(path)) GD.PushWarning($"YuGiOh's icon {path} is missing");
        return null;
    }
}
