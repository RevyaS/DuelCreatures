using System;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;

// What every zone view does the same way when presenting a change
public static class ZonePresentation
{
    /// <summary>Turns <paramref name="node"/> over, animated when the context's side animates.</summary>
    public static async Task Flip(PresentationContext? presentation, Card node, bool faceUp)
    {
        if(node.IsFront == faceUp) return;
        var flights = presentation?.Presenter.Flights;
        if(presentation is not null && flights is not null && Presenter.Animates(presentation.Side))
        {
            await flights.Flip(node, faceUp);
        }
        else
        {
            node.IsFront = faceUp;
        }
    }

    /// <summary>The snapshot of <paramref name="card"/> in <paramref name="snapshot"/>; fails when the change's snapshot doesn't hold it.</summary>
    public static CardSnapshot Find(ZoneSnapshot snapshot, CardBase card)
    {
        foreach(var shown in snapshot.Cards)
        {
            if(shown.Card.IsSame(card)) return shown;
        }
        throw new InvalidOperationException($"{card.Name} is not in the zone's snapshot: the change and its snapshot disagree");
    }

    /// <summary>How <paramref name="card"/> shows in a zone of several: its back while the zone hides its cards, its front with <paramref name="always"/> (to debug).</summary>
    public static CardSnapshot AsShown(CardSnapshot card, bool hidden, bool always)
        => always ? card with { Facing = Facing.UP } : hidden ? card with { Facing = Facing.DOWN } : card;

    public static Card CreateNode(CardSnapshot card)
    {
        var node = CardScenes.Create(card.Card);
        node.IsFront = card.IsFaceUp;
        return node;
    }
}
