using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Picking one (use this skill, which skill first, which option): the choices are cards in the %Row, and swiping one up
/// onto the %PickArea (everything above the prompt, from edge to edge) picks it; let go anywhere else, it goes back. A tap shows what a card stands for. Only Cancel
/// declines: a press elsewhere never does.
/// </summary>
[Tool]
public partial class SwipeUpPicker : InputView
{
    PromptHeader header = null!;
    SelectionGrid row = null!;
    PromptButtons buttons = null!;
    DropArea pickArea = null!;
    Control pickHint = null!;

    public override void _Ready()
    {
        base._Ready();
        if(Engine.IsEditorHint()) return;
        header = GetNode<PromptHeader>("%Header");
        row = GetNode<SelectionGrid>("%Row");
        buttons = GetNode<PromptButtons>("%Buttons");
        pickArea = GetNode<DropArea>("%PickArea");
        pickHint = GetNode<Control>("%PickHint");
        pickHint.Hide();
        pickArea.DragHoverChanged += hovering => pickHint.Visible = hovering;
    }

    /// <summary>
    /// The option swiped up, or (false, default) when declined with Cancel (<paramref name="canCancel"/>).
    /// <paramref name="showDetails"/> shows what a tapped option stands for.
    /// </summary>
    public async Task<(bool Picked, T Item)> PickOne<T>(string hint, IReadOnlyList<SwipeUpOption<T>> options, bool canCancel, Action<T> showDetails)
    {
        if(options.Count == 0) throw new ArgumentException($"{GetPath()}: nothing to pick from for \"{hint}\"", nameof(options));
        UpdatePrompt(hint);
        var items = row.Show(options.Select(option => option.Card));
        var picked = new TaskCompletionSource<int>();
        int IndexOf(Func<SelectableCard, bool> match) => items.Select((item, index) => (item, index)).First(entry => match(entry.item)).index;
        void OnPressed(SelectableCard pressed) => showDetails(options[IndexOf(item => ReferenceEquals(item, pressed))].Item);
        void OnDropped(Card node)
        {
            if(items.Any(item => item.Shows(node))) picked.TrySetResult(IndexOf(item => item.Shows(node)));
        }
        try
        {
            header.Hint = hint;
            header.HideCount();
            buttons.ShowsOk = false;
            buttons.CanCancel = canCancel;
            for(var i = 0; i < items.Count; i++)
            {
                items[i].Tag = options[i].Tag;
                items[i].Draggable = true;
            }
            row.CardPressed += OnPressed;
            pickArea.CardDropped += OnDropped;

            while(true)
            {
                var cancel = buttons.NextPress();
                var first = await Task.WhenAny(picked.Task, cancel);
                if(first == picked.Task) return (true, options[await picked.Task].Item);
                if(await cancel == PromptButton.Cancel) return (false, default!);
            }
        }
        finally
        {
            row.CardPressed -= OnPressed;
            pickArea.CardDropped -= OnDropped;
            pickHint.Hide();
            row.Clear();
            Close();
        }
    }
}
