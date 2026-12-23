using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;
using GdUnit4;
using Godot;

/// <summary>A card is only looks; what shows it decides whether it can be pressed.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class CardInputTests : ComponentTestBase
{
    static readonly string[] CardScenePaths =
    [
        CardScenes.BaseCardScene,
        "res://Games/Vanguard/Cards/VanguardCard.tscn",
        "res://Games/YuGiOh/Cards/YuGiOhCard.tscn",
        "res://Games/WeissSchwarz/Cards/WeissSchwarzCard.tscn",
        "res://Games/Hololive/Cards/HololiveCard.tscn",
    ];

    private async Task<(CardContainer Slot, Card Node)> Slot(bool takesPresses, Vector2? at = null)
    {
        var slot = new CardContainer { CardScale = CardScale, TakesPresses = takesPresses, MouseFilter = Control.MouseFilterEnum.Ignore };
        Stage.AddChild(slot);
        slot.Position = at ?? new(40, 40);
        slot.Size = CardSize;
        var node = CardScenes.Create(NewCards(1)[0]);
        slot.AddCard(node);
        await LaidOut();
        return (slot, node);
    }

    // No part of any game's card takes the mouse
    [TestCase]
    public async Task CardsAreOnlyLooks()
    {
        foreach(var path in CardScenePaths)
        {
            var card = GD.Load<PackedScene>(path).Instantiate<Card>();
            Stage.AddChild(card);
            await LaidOut();
            var taking = card.Descendants<Control>().Prepend(card).Where(part => part.MouseFilter != Control.MouseFilterEnum.Ignore);
            Same("", string.Join(", ", taking.Select(part => part.Name)), $"parts of {path} that take the mouse");
            card.Free();
        }
    }

    // What's beneath a card that isn't pressable gets the press
    [TestCase]
    public async Task PressesGoThroughCards()
    {
        var beneath = new Button { Position = new(40, 40), Size = CardSize };
        Stage.AddChild(beneath);
        var presses = 0;
        beneath.Pressed += () => presses++;
        var (slot, _) = await Slot(takesPresses: false);
        slot.CardPressed += _ => Check(false, "the card reported a press");
        await Tap(slot.GetGlobalRect().GetCenter());
        Same(1, presses, "presses beneath the card");
    }

    // A container that takes presses reports taps and long presses on its card
    [TestCase]
    public async Task ReportsPresses()
    {
        var (slot, node) = await Slot(takesPresses: true);
        List<Card> tapped = [], held = [];
        slot.CardPressed += tapped.Add;
        slot.CardLongPressed += held.Add;
        await Tap(slot.GetGlobalRect().GetCenter());
        await Tap(slot.GetGlobalRect().GetCenter(), heldFor: 0.8f);
        Check(tapped.Count == 1 && tapped[0] == node, $"{tapped.Count} tap(s)");
        Check(held.Count == 1 && held[0] == node, $"{held.Count} long press(es)");
    }

    // Taking presses can be switched while it holds a card, without reporting twice
    [TestCase]
    public async Task SwitchesPresses()
    {
        var (slot, _) = await Slot(takesPresses: false);
        var tapped = 0;
        slot.CardPressed += _ => tapped++;
        slot.TakesPresses = true;
        slot.TakesPresses = true;
        await Tap(slot.GetGlobalRect().GetCenter());
        Same(1, tapped, "taps while on");
        slot.TakesPresses = false;
        await Tap(slot.GetGlobalRect().GetCenter());
        Same(1, tapped, "taps once off");
    }

    // A card taken out leaves its input behind, and gets one from its next container
    [TestCase]
    public async Task InputStaysWithTheContainer()
    {
        var (from, node) = await Slot(takesPresses: true);
        var (to, _) = await Slot(takesPresses: true, at: new(400, 40));
        int fromTaps = 0, toTaps = 0;
        from.CardPressed += _ => fromTaps++;
        to.CardPressed += _ => toTaps++;
        from.RemoveCard();
        Check(node.MouseFilter == Control.MouseFilterEnum.Ignore && !node.Descendants<GestureDetector>().Any(), "the card taken out still takes presses");
        to.AddCard(node);
        await LaidOut();
        await Tap(to.GetGlobalRect().GetCenter());
        Same(0, fromTaps, "taps at the old container");
        Same(1, toTaps, "taps at the new one");
    }

    // A drag starts only while the card is draggable, and let go nowhere it comes back
    [TestCase]
    public async Task DragsWhileDraggable()
    {
        var (slot, node) = await Slot(takesPresses: true);
        var drags = 0;
        slot.CardDragging += _ => drags++;
        var center = slot.GetGlobalRect().GetCenter();
        await Drag(center, center + new Vector2(300, 300));
        Same(0, drags, "drags while it isn't draggable");
        slot.Draggable = true;
        await Drag(center, center + new Vector2(300, 300));
        Same(1, drags, "drags while it is");
        Check(!node.CurrentlyDragged && !CardDrag.IsDragging, "the card didn't come back");
    }

    // The card list reports the card pressed
    [TestCase]
    public async Task CardListReportsPresses()
    {
        var cards = NewCards(3);
        var list = await Put<CardListPanel>("res://Games/Shared/HUD/CardListPanel.tscn", 900, panel => panel.CardScale = CardScale);
        list.Setup("Test", cards);
        await LaidOut();
        List<Card> tapped = [];
        list.CardPressed += tapped.Add;
        await Tap(PlaceOf(list.ShownCards[1]).GetCenter());
        SameCards([ cards[1] ], tapped.Select(node => node.CurrentCard), "tapped");
    }

    // A card on an input screen: a tap always reads it, and picks it only while it may be picked
    [TestCase]
    public async Task SelectableCardTakesTaps()
    {
        var item = await Put<SelectableCard>("res://Games/Shared/HUD/Prompts/SelectableCard.tscn", 0, card => card.CardScale = CardScale);
        item.Show(NewCards(1)[0]);
        await LaidOut();
        int pressed = 0, picked = 0;
        item.Pressed += _ => pressed++;
        item.SelectPressed += _ => picked++;
        var center = item.GetNode<Control>("%CardSlot").GetGlobalRect().GetCenter();
        await Tap(center);
        Check(pressed == 1 && picked == 0, $"only to read: {pressed} pressed, {picked} picked");
        item.Selectable = true;
        await Tap(center);
        Check(pressed == 2 && picked == 1, $"selectable: {pressed} pressed, {picked} picked");
        item.CanSelect = false;
        await Tap(center);
        Check(pressed == 3 && picked == 1, $"the most are picked: {pressed} pressed, {picked} picked");
    }

    // An input screen's card drags onto what takes it, only while it's draggable
    [TestCase]
    public async Task SelectableCardDrags()
    {
        var item = await Put<SelectableCard>("res://Games/Shared/HUD/Prompts/SelectableCard.tscn", 0, card => card.CardScale = CardScale);
        item.Show(NewCards(1)[0]);
        var target = new DropArea { Position = new(400, 300), Size = new(200, 200) };
        Stage.AddChild(target);
        await LaidOut();
        List<Card> dropped = [];
        target.CardDropped += dropped.Add;
        var center = item.GetNode<Control>("%CardSlot").GetGlobalRect().GetCenter();
        await Drag(center, target.GetGlobalRect().GetCenter());
        Same(0, dropped.Count, "drops while it isn't draggable");
        item.Draggable = true;
        await Drag(center, target.GetGlobalRect().GetCenter());
        Check(dropped.Count == 1 && item.Shows(dropped[0]), $"{dropped.Count} drop(s)");
    }

    // An answer shown as a card is pressed on the card
    [TestCase]
    public async Task ChoiceTakesTaps()
    {
        var option = await Put<CardChoiceOption>("res://Games/Shared/HUD/Prompts/CardChoiceOption.tscn", 0, _ => {});
        option.Show(NewCards(1)[0], new CardChoice<int>(1, "Attack", FaceUp: true, Sideways: false), CardScale, null);
        await LaidOut();
        var presses = 0;
        option.Pressed += () => presses++;
        await Tap(option.GetNode<Control>("%CardSpace").GetGlobalRect().GetCenter());
        Same(1, presses, "presses");
    }

    // The deck builder's card reports taps, long presses and flicks
    [TestCase]
    public async Task CardViewTakesGestures()
    {
        var card = new VanguardCard(1, "Component Test", VanguardClans.ROYAL_PALADIN, 7000, 1, 5000, VanguardCardSkill.BOOST, VanguardTrigger.NONE);
        var view = CardView.Create("test", card, CardScale);
        Stage.AddChild(view);
        view.Position = new(40, 300);
        view.Size = CardSize;
        await LaidOut();
        int tapped = 0, held = 0, up = 0;
        view.Pressed += _ => tapped++;
        view.LongPressed += _ => held++;
        view.SwipedUp += _ => up++;
        var center = view.GetGlobalRect().GetCenter();
        await Tap(center);
        await Tap(center, heldFor: 0.8f);
        await Drag(center, center - new Vector2(0, 150));
        Check(tapped == 1 && held == 1 && up == 1, $"{tapped} tap(s), {held} long press(es), {up} flick(s) up");
    }
}
