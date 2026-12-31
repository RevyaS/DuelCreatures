using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// The number of each chain link over its card, wherever the card is shown: on its zone, held up from the hand, or on its way
/// somewhere. A pile (the Graveyard) shows one, the highest of the links in it, and so does a card activated twice. Put it over the
/// board and the card flights, full size; it never takes the mouse. The badges stay upright and inside this layer, as the
/// piles go past the screen's edge.
/// </summary>
public partial class ChainBadgeLayer : Control
{
    /// <summary>The badge drawn (ChainBadge.tscn): its root is an <see cref="IStatBadge"/>.</summary>
    [Export] public PackedScene BadgeScene { get; set; } = null!;
    /// <summary>A badge's height, as a ratio of its card's.</summary>
    [Export(PropertyHint.Range, "0.1, 1.5, 0.01")] public float BadgeSize { get; set; } = 0.55f;

    readonly record struct Place(object Key, Transform2D Card);

    // One for each place that has a number, used again as they change
    readonly List<(Control Node, int Number)> badges = [];
    Func<IReadOnlyList<ShownChainLink>>? links;
    ArcDriver? driver;

    /// <summary>The numbers shown now and where their centres are (global).</summary>
    public IReadOnlyList<(int Number, Vector2 Center)> Shown => badges.Where(badge => badge.Node.Visible)
        .Select(badge => (badge.Number, badge.Node.GetGlobalTransform() * (badge.Node.Size / 2))).ToList();

    /// <summary>Shows <paramref name="links"/>, read each frame, on the board <paramref name="driver"/> shows.</summary>
    public void Follow(Func<IReadOnlyList<ShownChainLink>> links, ArcDriver driver)
    {
        this.links = links;
        this.driver = driver;
    }

    public override void _Ready() => MouseFilter = MouseFilterEnum.Ignore;

    // Each frame: the cards move
    public override void _Process(double delta)
    {
        if(links is null || driver is null) return;
        var numbers = links().Select(link => (link.Number, Place: PlaceOf(link.Card, driver)))
            .Where(link => link.Place is not null)
            .GroupBy(link => link.Place!.Value.Key, ReferenceEqualityComparer.Instance)
            .Select(place => place.MaxBy(link => link.Number)).ToList();
        for(int i = 0; i < Math.Max(numbers.Count, badges.Count); i++)
        {
            if(i == badges.Count) badges.Add((NewBadge(), 0));
            var (node, shown) = badges[i];
            node.Visible = i < numbers.Count;
            if(!node.Visible) continue;
            var (number, place) = numbers[i];
            Put(node, place!.Value.Card);
            if(number == shown) continue;
            ((IStatBadge)node).Show(number, animate: false);
            badges[i] = (node, number);
        }
    }

    private Control NewBadge()
    {
        var badge = BadgeScene.Instantiate<Control>();
        if(badge is not IStatBadge) throw new InvalidOperationException($"{BadgeScene.ResourcePath}'s root must be an {nameof(IStatBadge)}");
        AddChild(badge);
        return badge;
    }

    // Where the card is shown, and what shares its number: a pile's cards all do. Null while nothing shows it
    private static Place? PlaceOf(CardBase card, ArcDriver driver)
    {
        var presenter = driver.ContextFor(BoardSide.Both).Presenter;
        // Above the board: rising, held up or flying
        if(presenter.Flights?.FindCopyOf(card) is { } copy) return new(card, copy.GetGlobalTransform());

        var location = presenter.Sightings.LastLocation(card) ?? driver.Views.FirstOrDefault(view => view.FindCardNode(card) is not null);
        if(location is null) return null;
        var at = location.FindCardNode(card)?.GetGlobalTransform() ?? location.GetCardTransform(card);
        return new(location is StackZone ? location : card, at);
    }

    private void Put(Control badge, Transform2D card)
    {
        var toLayer = GetGlobalTransform().AffineInverse() * card;
        badge.Scale = Vector2.One * (toLayer.Y.Length() * SizeConstants.CardDefaultSize.Y * BadgeSize / badge.Size.Y);
        var size = badge.Size * badge.Scale;
        var corner = toLayer * (SizeConstants.CardDefaultSize / 2) - size / 2;
        badge.Position = corner.Clamp(Vector2.Zero, (Size - size).Max(Vector2.Zero));
    }
}
