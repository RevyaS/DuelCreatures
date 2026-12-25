using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using Godot;
using static SceneHelper;

/// <summary>A card in a <see cref="DeckCardStrip"/>.</summary>
public sealed record StripCard(string Id, CardBase Card, string Badge, bool Dimmed = false);

/// <summary>
/// Cards in rows that grow to the right, for a list scrolled sideways: moves up and down are then free to put cards in and
/// take them out. As many rows as fit its height at about <see cref="CardScale"/>, the cards sized to fill it exactly. Put it
/// in a ScrollContainer that only scrolls sideways.
/// </summary>
public partial class DeckCardStrip : Container
{
    const string CardScene = "res://Screens/DeckBuilder/DeckCard.tscn";

    /// <summary>The size the cards should have about, as a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale { get; set { field = value; Arrange(); } } = 0.35f;
    [Export] public int Separation { get; set { field = value; Arrange(); } } = 12;
    /// <summary>Room around the cards, for what sticks out of them (e.g. a grade).</summary>
    [Export] public int Padding { get; set { field = value; Arrange(); } } = 14;
    /// <summary>How much bigger a changed card gets for a moment, and for how many seconds.</summary>
    [Export] public float PopScale { get; set; } = 1.12f;
    [Export] public float PopTime { get; set; } = 0.18f;

    readonly Dictionary<string, TappableCard> shown = [];
    List<string> order = [];

    /// <summary>All with the id of the card.</summary>
    public event Action<string>? Pressed, LongPressed, SwipedUp, SwipedDown;

    /// <summary>The ids shown, in order.</summary>
    public IReadOnlyList<string> Ids => order;

    /// <summary>Shows <paramref name="cards"/>, keeping the nodes of those already shown (and so the scroll and the press on them).</summary>
    public void Show(IEnumerable<StripCard> cards)
    {
        var next = cards.ToList();
        order = next.Select(card => card.Id).ToList();
        foreach(var gone in shown.Keys.Except(order).ToList())
        {
            RemoveChild(shown[gone]);
            shown[gone].QueueFree();
            shown.Remove(gone);
        }
        foreach(var card in next)
        {
            var node = shown.TryGetValue(card.Id, out var existing) ? existing : shown[card.Id] = Add(card);
            node.BadgeText = card.Badge;
            node.Dimmed = card.Dimmed;
        }
        Arrange();
    }

    /// <summary>Scrolls to a card and makes it stand out for a moment.</summary>
    public async void Reveal(string id)
    {
        // Once it has its place
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if(!IsInstanceValid(this) || !shown.TryGetValue(id, out var node)) return;
        (GetParent() as ScrollContainer)?.EnsureControlVisible(node);
        node.PivotOffset = node.Size / 2;
        var pop = node.CreateTween();
        pop.TweenProperty(node, "scale", Vector2.One * PopScale, PopTime / 2);
        pop.TweenProperty(node, "scale", Vector2.One, PopTime / 2);
    }

    public override Vector2 _GetMinimumSize()
    {
        var (rows, scale) = Fit();
        var columns = Mathf.CeilToInt(order.Count / (float)rows);
        return new(Mathf.Max(0, columns * (SizeConstants.CardDefaultSize.X * scale + Separation) - Separation) + 2 * Padding, 0);
    }

    public override void _Notification(int what)
    {
        if(what == NotificationResized) UpdateMinimumSize();
        else if(what == NotificationSortChildren) Place();
    }

    private void Arrange()
    {
        UpdateMinimumSize();
        QueueSort();
    }

    // How many rows, and the cards' scale that fills the height with them
    private (int Rows, float Scale) Fit()
    {
        var height = SizeConstants.CardDefaultSize.Y;
        var room = Size.Y - 2 * Padding + Separation;
        var rows = Mathf.Max(1, Mathf.RoundToInt(room / (height * CardScale + Separation)));
        return (rows, Mathf.Max(0.05f, (room / rows - Separation) / height));
    }

    private void Place()
    {
        var (rows, scale) = Fit();
        var size = SizeConstants.CardDefaultSize * scale;
        for(var i = 0; i < order.Count; i++)
        {
            var node = shown[order[i]];
            if(!Mathf.IsEqualApprox(node.CardScale, scale)) node.CardScale = scale;
            FitChildInRect(node, new(new Vector2(Padding, Padding) + new Vector2(i / rows * (size.X + Separation), i % rows * (size.Y + Separation)), size));
        }
    }

    private TappableCard Add(StripCard card)
    {
        var node = GetScene<TappableCard>(CardScene);
        node.Show(card.Card);
        node.Pressed += () => Pressed?.Invoke(card.Id);
        node.LongPressed += () => LongPressed?.Invoke(card.Id);
        node.SwipedUp += () => SwipedUp?.Invoke(card.Id);
        node.SwipedDown += () => SwipedDown?.Invoke(card.Id);
        AddChild(node);
        return node;
    }
}
