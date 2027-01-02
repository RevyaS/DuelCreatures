using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// Looking at cards without answering anything: a tapped card shows its <paramref name="details"/>, a tapped listing zone
/// lists its cards on the <paramref name="list"/>. A tap that answers what <paramref name="input"/> asks isn't also a look.
/// While details show, a tap on another card shows that one's instead, and does nothing else on the board; drags work as ever.
/// <paramref name="isSpent"/>: whether a card listed from a zone can't be used from there anymore, which darkens it; none are when null.
/// </summary>
public sealed class CardInspector(CardList list, CardDetailsOverlay details, InputBoard input, Func<ICardSpace, CardBase, bool>? isSpent = null) : ICardLister
{
    // The zone whose cards the list is showing
    ICardSpace? listedZone;

    ArcDriver? driver;

    /// <summary>Follows the taps on the board <paramref name="driver"/> shows, and on the list.</summary>
    public void Follow(ArcDriver driver)
    {
        this.driver = driver;
        details.Look = LookAt;
        // The list covers the board
        details.CanDragFrom = point => !list.IsShowing && driver.Views.Any(view => UnderPointer.Contains((Control)view, point));
        driver.ZoneInspected += List;
        driver.CardInspected += (view, card) => Inspect(view, card);
        list.CardPressed += OnListedCardPressed;
    }

    /// <summary>
    /// A press outside <paramref name="bubble"/> on the card it's open for shows that one's details; on another card,
    /// does what a tap on it does.
    /// </summary>
    public void Follow(CardBubble bubble) => bubble.PressedOutside += (point, open) =>
    {
        if(driver?.SeenAt(point) is not var (view, card) || card is null) return;
        if(card.IsSame(open.Card)) details.Show(open);
        else if(!Inspect(view, card) && view.Space is { } zone) input.Gestures.Publish(new CardClicked(card, zone));
    };

    /// <summary>Lists <paramref name="zone"/>'s cards, titled <paramref name="title"/>; nothing when it's empty.</summary>
    public void List(string title, ICardSpace zone) => List(title, zone, ZoneSnapshot.Of(zone).Cards.Select(card => card.Card).ToList());

    private void List(string title, ICardSpace zone, IReadOnlyList<CardBase> cards)
    {
        if(cards.Count == 0) return;
        listedZone = zone;
        list.Show(title, cards, isSpent is null ? null : card => isSpent(zone, card));
    }

    /// <summary>Lists <paramref name="cards"/>, which are in no zone of their own (e.g. attached to a card).</summary>
    public void List(string title, IReadOnlyList<CardBase> cards)
    {
        listedZone = null;
        list.Show(title, cards);
    }

    private void List(IZoneView view)
    {
        if(view.Space is { } zone && driver is not null) List(((Node)view).Name.ToString().Capitalize(), zone, driver.ListedIn(view));
    }

    // A tap at point while details show; whether it shows others in their place
    private bool LookAt(Vector2 point)
    {
        // The list covers the board
        if(list.IsShowing) return list.CardAt(point) is { } listed && InspectListed(listed);
        if(driver?.SeenAt(point) is not var (view, card)) return false;
        if(card is not null) return Inspect(view, card);
        List(view);
        return false;
    }

    private bool Inspect(IZoneView view, CardBase card)
    {
        if(view.Space is { } zone && input.Takes(new CardClicked(card, zone))) return false;
        details.Show(new CardDetail(card, view.Space, []));
        return true;
    }

    private void OnListedCardPressed(Card node) => InspectListed(node);

    private bool InspectListed(Card node)
    {
        if(node.CurrentCard is not { } card) return false;
        details.Show(new CardDetail(card, listedZone, []));
        return true;
    }
}
