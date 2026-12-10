using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ArC.CardGames.Components;

/// <summary>
/// Card selection: the offered cards, enlarged, in the %Grid (a SelectionGrid), each with where it is (its location
/// tag) and, for a counter blast or charge, how it will face. A tap on a card shows its details in the %DetailsSpace;
/// its select button picks it (numbered in picking order), again drops it; select buttons on unpicked cards are off once
/// the most are picked. OK answers once the count fits; Cancel, shown when the question may be declined, answers
/// nothing. Above, the asking skill (a ResolvingSkillDetails banner, if the layout has one) and the %Header. A
/// filterable request (e.g. "declare a card name") shows the layout's %Filter: typing keeps only the cards whose name
/// has the text.
/// <para>
/// Layouts: CardSelectScreen.tscn (the board hidden above), CardSelectSheet.tscn (only the bottom; above it the board
/// shows as it is and its cards can be tapped for their details) and CardSelectOverBoard.tscn (a %FieldFocus above
/// enlarges the whole board to fit there while the screen is up; its cards can be tapped too).
/// </para>
/// </summary>
[Tool]
public partial class CardSelectScreen : InputScreen
{
    PromptHeader header = null!;
    SelectionGrid grid = null!;
    PromptButtons buttons = null!;
    LineEdit? filter;
    FieldFocus? fieldFocus;
    Control? boardRoot;

    /// <summary>A card was tapped: show its details.</summary>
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
        fieldFocus = GetNodeOrNull<FieldFocus>("%FieldFocus");
        if(fieldFocus is not null)
        {
            // Fitted once the screen is up and laid out, and again whenever the field rect moves
            fieldFocus.ItemRectChanged += Refit;
            VisibilityChanged += () => { if(Visible) Refit(); else fieldFocus.Release(); };
        }
    }

    /// <summary>The board a layout with a %FieldFocus enlarges (once the game is shown).</summary>
    public void Attach(Control boardRoot) => this.boardRoot = boardRoot;

    // Collapsed, the board shows as it is; back up, it's enlarged again once the layer is back in place
    protected override async void OnCollapsedChanged(bool collapsed)
    {
        if(fieldFocus is null) return;
        if(collapsed)
        {
            fieldFocus.Release();
            return;
        }
        while(Layer is { } layer && !IsCollapsed && !Mathf.IsZeroApprox(layer.Position.Y))
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Refit();
    }

    // The whole board, fitted after a frame so the layout has taken any change first
    private async void Refit()
    {
        if(fieldFocus is null || !IsInsideTree()) return;
        fieldFocus.Redraw();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if(!Visible || IsCollapsed || boardRoot is null) return;
        fieldFocus.Focus(boardRoot, [ boardRoot ]);
    }

    /// <summary>The picks answering <paramref name="request"/>, in picking order; none when cancelled.</summary>
    public async System.Threading.Tasks.Task<IReadOnlyList<CardBase>> ChooseCards(CardSelectRequest request)
    {
        UpdatePrompt(request.Hint);
        var selection = new CardSelection<CardBase>(request.Cards, request.Minimum, request.Maximum);
        var items = grid.LoadCards(selection, card => card);
        try
        {
            header.Hint = request.Hint;
            header.ShowTurnOrder(request.GoesFirst);
            header.ListenToUpdates(selection);
            buttons.ShowsOk = true;
            buttons.CanCancel = request.CanCancel;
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
                // item.Facing = item.Card.IsFaceUp ? FacingMark.FaceUp : FacingMark.FaceDown;
                item.Facing = request.FacingOf?.Invoke(item.Card, selection.IsPicked(item.Card)) ?? FacingMark.None;
            }
        }
    }
}
