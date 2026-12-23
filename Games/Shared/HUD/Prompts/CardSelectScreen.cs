using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArC.CardGames.Components;

/// <summary>
/// Card selection: the offered cards in the %Grid, each with its location tag and, if asked, how it will face. A tap
/// shows a card's details; its select button picks or drops it. A filterable request (e.g. "declare a card name") shows
/// the %Filter.
/// <para>
/// Layouts: CardSelectScreen.tscn (the board hidden above), CardSelectSheet.tscn (only the bottom, the board above as it
/// is) and CardSelectOverBoard.tscn (a %FieldFocus above enlarges the whole board to fit there).
/// </para>
/// </summary>
[Tool]
public partial class CardSelectScreen : InputScreen
{
    PromptHeader header = null!;
    SelectionGrid grid = null!;
    PromptButtons buttons = null!;
    LineEdit? filter;
    // Only a layout with a %FieldFocus has one
    EnlargedField? enlarged;

    public event Action<CardBase>? CardPressed;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        header = GetNode<PromptHeader>("%Header");
        grid = GetNode<SelectionGrid>("%Grid");
        buttons = GetNode<PromptButtons>("%Buttons");
        filter = GetNodeOrNull<LineEdit>("%Filter");
        if(filter is not null) filter.Visible = false;
        grid.CardPressed += card => CardPressed?.Invoke(card.Card);
        if(GetNodeOrNull<FieldFocus>("%FieldFocus") is { } focus) enlarged = new(this, focus);
    }

    /// <summary>The board a layout with a %FieldFocus enlarges (once the game is shown).</summary>
    public void Attach(Control boardRoot) => enlarged?.Show(boardRoot, [ boardRoot ]);

    protected override void OnCollapsedChanged(bool collapsed) => enlarged?.OnCollapsedChanged(collapsed);

    /// <summary>The picks answering <paramref name="request"/>, in picking order; none when cancelled.</summary>
    public async System.Threading.Tasks.Task<IReadOnlyList<CardBase>> ChooseCards(CardSelectRequest request)
    {
        UpdatePrompt(request.Hint);
        var selection = new CardSelection<CardBase>(request.Question);
        var items = grid.LoadCards(selection, card => card);
        try
        {
            header.Hint = request.Hint;
            header.ShowTurnOrder(request.GoesFirst);
            header.ListenToUpdates(selection);
            buttons.ShowsOk = true;
            buttons.CanCancel = request.Question.CanCancel;
            buttons.ListenToUpdates(selection);
            foreach(var item in items) item.Tag = request.TagOf(item.Card);
            selection.Changed += ShowFacing;
            ShowFacing();
            if(request.Filterable)
            {
                if(filter is null) throw new InvalidOperationException($"{GetPath()}: a filterable card selection needs a %Filter (LineEdit) in the layout");
                filter.Text = string.Empty;
                filter.Visible = true;
                filter.TextChanged += Filter;
            }

            while(true)
            {
                switch(await buttons.NextPress())
                {
                    case PromptButton.Ok when selection.CanConfirm:
                        return selection.Picks.ToList();
                    case PromptButton.Cancel:
                        return [];
                }
            }
        }
        finally
        {
            selection.Changed -= ShowFacing;
            // Only a filterable request connected it (Godot complains about removing a connection it doesn't have)
            if(filter is not null && request.Filterable)
            {
                filter.TextChanged -= Filter;
                filter.Visible = false;
            }
            header.HideCount();
            header.ShowTurnOrder(null);
            buttons.Unfollow();
            grid.Clear();
            Close();
        }

        // Picked cards stay shown, so the count on the header always matches what can be seen
        void Filter(string text)
        {
            foreach(var item in items)
                item.Visible = selection.IsPicked(item.Card) || item.Card.Name.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        void ShowFacing()
        {
            foreach(var item in items) {
                item.Facing = request.FacingOf?.Invoke(item.Card, selection.IsPicked(item.Card)) ?? FacingMark.None;
            }
        }
    }
}
