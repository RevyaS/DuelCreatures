using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// A question about cards, answered by its buttons (e.g. "Redraw your hand?" over the hand): the cards only to read in
/// the %Grid (a SelectionGrid; a tap shows the card's details), the question in the %Header, and OK and Cancel in
/// %Buttons reading the two answers. Above, the asking skill (a ResolvingSkillDetails banner, if the layout has one).
/// </summary>
[Tool]
public partial class CardPromptScreen : InputScreen
{
    PromptHeader header = null!;
    SelectionGrid grid = null!;
    PromptButtons buttons = null!;

    /// <summary>
    /// The top (%SwipeArea) is see-through and lets presses reach the board, so the board shows above the prompt;
    /// off, it's the layout's dark panel.
    /// </summary>
    [Export] public bool SeeThroughTop { get; set; }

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
        if(SeeThroughTop)
        {
            var top = GetNode<Control>("%SwipeArea");
            top.SelfModulate = Colors.Transparent;
            top.MouseFilter = MouseFilterEnum.Ignore;
        }
    }

    /// <summary>
    /// <paramref name="question"/> about <paramref name="cards"/>: true for <paramref name="yes"/> (OK), false for
    /// <paramref name="no"/> (Cancel). <paramref name="goesFirst"/>, when set (the mulligan), shows whether the player
    /// goes first or second.
    /// </summary>
    public async Task<bool> Confirm(IReadOnlyList<CardBase> cards, string question, string yes, string no, bool? goesFirst = null)
    {
        UpdatePrompt(question);
        grid.Show(cards);
        try
        {
            header.Hint = question;
            header.HideCount();
            header.ShowTurnOrder(goesFirst);
            buttons.UseTexts(yes, no);
            buttons.ShowsOk = true;
            buttons.CanConfirm = true;
            buttons.CanCancel = true;
            return await buttons.NextPress() == PromptButton.Ok;
        }
        finally
        {
            header.ShowTurnOrder(null);
            buttons.ResetTexts();
            grid.Clear();
            Close();
        }
    }
}
