using System.Linq;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// Looking at cards without answering anything: a tapped card shows its <paramref name="details"/>, a tapped listing zone
/// lists its cards on the <paramref name="list"/>. A tap that answers what <paramref name="input"/> asks isn't also a look.
/// </summary>
public sealed class CardInspector(CardList list, CardDetailsOverlay details, InputBoard input)
{
    // The zone whose cards the list is showing
    ICardSpace? listedZone;

    /// <summary>Follows the taps on the board <paramref name="driver"/> shows, and on the list.</summary>
    public void Follow(ArcDriver driver)
    {
        driver.ZoneInspected += view => { if(view.Space is { } zone) List(((Node)view).Name, zone); };
        driver.CardInspected += OnCardInspected;
        list.CardPressed += OnListedCardPressed;
    }

    /// <summary>Lists <paramref name="zone"/>'s cards, titled <paramref name="title"/>; nothing when it's empty.</summary>
    public void List(string title, ICardSpace zone)
    {
        var cards = ZoneSnapshot.Of(zone).Cards.Select(card => card.Card).ToList();
        if(cards.Count == 0) return;
        listedZone = zone;
        list.Show(title, cards);
    }

    private void OnCardInspected(IZoneView view, CardBase card)
    {
        if(view.Space is { } zone && input.Takes(new CardClicked(card, zone))) return;
        details.Show(new CardDetail(card, view.Space, []));
    }

    private void OnListedCardPressed(Card node)
    {
        // While the list offers cards to pick (cards draggable), the pick shows what each card stands for instead
        if(list.CardsDraggable) return;
        if(node.CurrentCard is { } card) details.Show(new CardDetail(card, listedZone, []));
    }
}
