using System;
using ArC.CardGames.Vanguard.Cards;

/// <summary>Which card pool is played with, and its cards. The pools are files the DataGenerator scene makes.</summary>
public sealed class CardPools(RevDataManager files)
{
    const string Directory = "Data/GameData";

    /// <summary>The card factory the game plays with, swap it for the project's own factory. See <see cref="CardRegistry"/>.</summary>
    public static readonly Type CardFactory = typeof(VanguardCardsFactory);

    CardCatalog? cards;

    /// <summary>The pool played with.</summary>
    public CardPoolType Type { get; } = CardPoolType.ORIGINAL;

    /// <summary>Whether the pool is generated: without it there are no <see cref="Cards"/>.</summary>
    public bool Exists => cards is not null || files.Exists(PathOf(Type));

    /// <summary>The pool's cards, loaded on first use.</summary>
    public CardCatalog Cards => cards ??= new CardCatalog(Type, files.Load<CardPool>(PathOf(Type)));

    public static string PathOf(CardPoolType type) => type switch
    {
        CardPoolType.ORIGINAL => $"{Directory}/CardPool.Original.dat",
        CardPoolType.BALANCED => $"{Directory}/CardPool.Balanced.dat",
        _ => throw new NotSupportedException($"Card Pool Not Supported {type}")
    };
}
