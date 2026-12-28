using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArC.CardGames.Components;

/// <summary>
/// Every card of a game's card factories, by an id made of where it is in the factory (e.g. "CyberDragons.CyberDragonCore",
/// "Members.AZKi.AZKi_HSDO1_009"): saved decks refer to cards by it. With several factories the id starts with the
/// factory's name ("BloomLogicCards.GateAccess"). Tokens are left out, and a card the factories have twice counts once:
/// the same name on another kind of card is another card (a Nivel Arena leader and the unit named after it), and so is
/// the same name with another number where ArC tells cards apart by it (Hololive, One Piece).
/// </summary>
public sealed class FactoryCards<TCard>(params Type[] factories) where TCard : CardBase
{
    readonly Lazy<IReadOnlyDictionary<string, TCard>> cards = new(() => factories
        .SelectMany(factory => Find(factory, factories.Length == 1 ? "" : $"{factory.Name}."))
        .Where(found => found.Card is not IToken)
        .DistinctBy(found => KindOf(found.Card))
        .ToDictionary(found => found.Id, found => found.Card));

    public IEnumerable<string> Ids => cards.Value.Keys;

    public bool Contains(string id) => cards.Value.ContainsKey(id);

    /// <summary>The factory's card, to read; a game gets copies of it.</summary>
    public TCard Get(string id) => cards.Value.TryGetValue(id, out var card)
        ? card
        : throw new KeyNotFoundException($"No card with id {id} in {FactoryNames}");

    /// <summary>The id of a factory card, found by its kind and copy key since cards don't carry it.</summary>
    public string IdOf(CardBase card) => cards.Value.FirstOrDefault(found => KindOf(found.Value) == KindOf(card)).Key
        ?? throw new KeyNotFoundException($"{card.Name} is not in {FactoryNames}");

    private static (Type Type, string CopyKey) KindOf(CardBase card) => (card.GetType(), card.CopyKey);

    private string FactoryNames => string.Join(", ", factories.Select(factory => factory.Name));

    // Some factories hold their cards in properties, others in fields
    private static IEnumerable<(string Id, TCard Card)> Find(Type type, string path)
    {
        const BindingFlags All = BindingFlags.Public | BindingFlags.Static;
        foreach(var property in type.GetProperties(All).Where(property => typeof(TCard).IsAssignableFrom(property.PropertyType) && property.GetIndexParameters().Length == 0))
        {
            yield return (path + property.Name, (TCard)property.GetValue(null)!);
        }
        foreach(var field in type.GetFields(All).Where(field => typeof(TCard).IsAssignableFrom(field.FieldType)))
        {
            yield return (path + field.Name, (TCard)field.GetValue(null)!);
        }
        foreach(var nested in type.GetNestedTypes())
        {
            foreach(var found in Find(nested, $"{path}{nested.Name}.")) yield return found;
        }
    }
}
