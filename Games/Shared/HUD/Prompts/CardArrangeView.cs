using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Premade;
using Godot;

/// <summary>
/// Putting cards in order (e.g. "Put them on the bottom of the deck in any order"): dragging a card in the %Grid moves it
/// to the place under the finger. OK answers with the order shown, first to last: the first is the topmost in the deck.
/// What each end means is written there: %FirstEnd above the first card, at the left, %LastEnd under the last, at the right
/// (true in several rows too).
/// </summary>
[Tool]
public partial class CardArrangeView : InputView
{
    /// <summary>How the card being dragged is tinted.</summary>
    [Export] public Color DraggedTint { get; set; } = new(1, 1, 1, 0.6f);

    /// <summary>The ends when the cards go on top of the deck: the first card, then the last.</summary>
    [ExportGroup("On top of the deck")]
    [Export] public string TopFirstText { get; set; } = "« Top of the deck";
    [Export] public string TopLastText { get; set; } = "Lowest of these »";
    /// <summary>The ends when the cards go to the bottom of the deck: the first card, then the last.</summary>
    [ExportGroup("On the bottom of the deck")]
    [Export] public string BottomFirstText { get; set; } = "« Topmost of these";
    [Export] public string BottomLastText { get; set; } = "Bottom of the deck »";

    Label firstEnd = null!, lastEnd = null!;
    PromptHeader header = null!;
    SelectionGrid grid = null!;
    PromptButtons buttons = null!;

    public event Action<CardBase>? CardPressed;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        firstEnd = GetNode<Label>("%FirstEnd");
        lastEnd = GetNode<Label>("%LastEnd");
        header = GetNode<PromptHeader>("%Header");
        grid = GetNode<SelectionGrid>("%Grid");
        buttons = GetNode<PromptButtons>("%Buttons");
        grid.CardPressed += card => CardPressed?.Invoke(card.Card);
    }

    /// <summary>
    /// Every one of <paramref name="cards"/>, in the order the player put them. <paramref name="goTo"/>: the end of the deck
    /// they go to, which the ends of the order are named after; null when they go to neither, and nothing is written.
    /// </summary>
    public async Task<IReadOnlyList<CardBase>> Arrange(IReadOnlyList<CardBase> cards, string question, DeckEnd? goTo)
    {
        UpdatePrompt(question);
        firstEnd.Visible = lastEnd.Visible = goTo is not null;
        (firstEnd.Text, lastEnd.Text) = goTo == DeckEnd.Top ? (TopFirstText, TopLastText) : (BottomFirstText, BottomLastText);
        var items = grid.Show(cards);
        try
        {
            header.Hint = question;
            header.HideCount();
            buttons.ShowsOk = true;
            buttons.CanConfirm = true;
            buttons.CanCancel = false;
            foreach(var item in items) MakeDraggable(item, items);
            while(await buttons.NextPress() != PromptButton.Ok) {}
            return items.OrderBy(item => item.GetIndex()).Select(item => item.Card).ToList();
        }
        finally
        {
            grid.Clear();
            Close();
        }
    }

    // A drag moves the card to the place of the card nearest the finger
    private void MakeDraggable(SelectableCard item, IReadOnlyList<SelectableCard> items)
    {
        var gestures = item.Gestures;
        gestures.Drags = true;
        gestures.ScrollsParent = false;
        gestures.DragStarted += _ => item.Modulate = DraggedTint;
        gestures.DragMoved += pointer =>
        {
            var nearest = items.MinBy(other => other.GetGlobalRect().GetCenter().DistanceSquaredTo(pointer));
            if(nearest is not null && !nearest.IsSame(item)) item.GetParent().MoveChild(item, nearest.GetIndex());
        };
        gestures.DragEnded += _ => item.Modulate = Colors.White;
        gestures.DragCancelled += () => item.Modulate = Colors.White;
    }
}
