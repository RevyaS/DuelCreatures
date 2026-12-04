using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// Putting cards in order (e.g. "Put them on the bottom of the deck in any order"): the cards in the %Grid (a
/// SelectionGrid), first to last; dragging a card moves it to the place under the finger, the others making room. A tap
/// shows the card's details. The question in the %Header; OK in %Buttons answers with the order shown. Above, the
/// asking skill (a ResolvingSkillDetails banner, if the layout has one).
/// </summary>
[Tool]
public partial class CardArrangeScreen : InputScreen
{
    /// <summary>How the card being dragged is tinted.</summary>
    [Export] public Color DraggedTint { get; set; } = new(1, 1, 1, 0.6f);

    PromptHeader header = null!;
    SelectionGrid grid = null!;
    PromptButtons buttons = null!;

    /// <summary>A card was tapped: show its details.</summary>
    public event Action<CardBase>? CardPressed;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        header = GetNode<PromptHeader>("%Header");
        grid = GetNode<SelectionGrid>("%Grid");
        buttons = GetNode<PromptButtons>("%Buttons");
        grid.CardPressed += card => CardPressed?.Invoke(card.Card);
    }

    /// <summary>Every one of <paramref name="cards"/>, in the order the player put them.</summary>
    public async Task<IReadOnlyList<CardBase>> Arrange(IReadOnlyList<CardBase> cards, string question)
    {
        UpdatePrompt(question);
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
            // The order shown: the items' order in their container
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
        var gestures = item.GetNode<GestureDetector>("%Gestures");
        gestures.Drags = true;
        gestures.ScrollsParent = false;
        gestures.DragStarted += _ => item.Modulate = DraggedTint;
        gestures.DragMoved += pointer =>
        {
            var nearest = items.MinBy(other => other.GetGlobalRect().GetCenter().DistanceSquaredTo(pointer));
            if(nearest is not null && !ReferenceEquals(nearest, item)) item.GetParent().MoveChild(item, nearest.GetIndex());
        };
        gestures.DragEnded += _ => item.Modulate = Colors.White;
        gestures.DragCancelled += () => item.Modulate = Colors.White;
    }
}
