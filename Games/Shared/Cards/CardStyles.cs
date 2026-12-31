using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// Each card game's look (its CardGameStyle resource), by the type of its cards: a Vanguard card is shown with
/// Vanguard's card scene, art folder and sleeves. The games are listed once, in CardGames.RegisterStyles. A card
/// whose type no game claims fails, naming the type.
/// </summary>
public static class CardStyles
{
    static readonly Dictionary<Type, CardGameStyle> byCardType = [];
    static bool registered;

    /// <summary>Makes <typeparamref name="TCard"/> and its subtypes shown with the style at <paramref name="path"/>, their art told apart by <paramref name="numberOf"/> too where names aren't enough.</summary>
    public static void Register<TCard>(string path, Func<TCard, ArtNumber>? numberOf = null) where TCard : CardBase
    {
        var style = ResourceLoader.Load<CardGameStyle>(path)
            ?? throw new InvalidOperationException($"No {nameof(CardGameStyle)} at {path} (for {typeof(TCard).Name})");
        if(string.IsNullOrWhiteSpace(style.Id)) throw new InvalidOperationException($"{path} has no {nameof(CardGameStyle.Id)}");
        if(byCardType.Values.FirstOrDefault(other => other.Id == style.Id && !other.IsSame(style)) is { } clash)
        {
            throw new InvalidOperationException($"{path} and {clash.ResourcePath} share the id \"{style.Id}\"");
        }
        if(style.DefaultSleeve is null) throw new InvalidOperationException($"{path} has no {nameof(CardGameStyle.DefaultSleeve)}");
        style.NumberOf = numberOf is null ? null : card => numberOf((TCard)card);
        byCardType[typeof(TCard)] = style;
    }

    public static CardGameStyle For(CardBase card) => For(card.GetType());

    public static CardGameStyle For<TCard>() where TCard : CardBase => For(typeof(TCard));

    private static CardGameStyle For(Type cardType)
    {
        EnsureRegistered();
        for(var type = cardType; type is not null; type = type.BaseType)
        {
            if(byCardType.TryGetValue(type, out var style)) return style;
        }
        throw new InvalidOperationException($"No card game's style shows a {cardType.Name}: register its game in {nameof(CardGames)}.{nameof(CardGames.RegisterStyles)}");
    }

    private static void EnsureRegistered()
    {
        if(registered) return;
        registered = true;
        CardGames.RegisterStyles();
    }
}
