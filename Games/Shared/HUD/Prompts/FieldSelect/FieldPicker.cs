using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

/// <summary>
/// Picks on the board for the screen holding it: asks a <see cref="FieldSelectStrategy{TAnswer}"/> one gesture at a time,
/// with the screen's <paramref name="header"/> and <paramref name="buttons"/>, and its <paramref name="row"/> of cards to
/// place if it has one. Where the board shows meanwhile (enlarged, or as it is) is the screen's own business.
/// </summary>
public sealed class FieldPicker(PromptHeader header, PromptButtons buttons, SelectionGrid? row = null)
{
    /// <summary>Shows what <paramref name="strategy"/> asks, before <see cref="Pick"/>: the screen may have to lay it out first.</summary>
    public void Show<TAnswer>(FieldSelectStrategy<TAnswer> strategy)
    {
        if(row is null && strategy.Row is not null) throw new InvalidOperationException($"\"{strategy.Prompt}\" needs a row of cards, which this screen doesn't have");
        header.Hint = strategy.Prompt;
        header.HideCount();
        if(row is null) return;
        row.Clear();
        row.Visible = strategy.Row is not null;
    }

    /// <summary>The answer given on <paramref name="input"/>, until OK or the pick that answers; nothing when cancelled.</summary>
    public async Task<IReadOnlyList<TAnswer>> Pick<TAnswer>(FieldSelectStrategy<TAnswer> strategy, InputBoard input)
    {
        try
        {
            buttons.ShowsOk = !strategy.AnswersOnPick;
            buttons.CanCancel = strategy.CanCancel;
            buttons.UseTexts(strategy.ConfirmText ?? buttons.OkText, strategy.DeclineText ?? buttons.CancelText);
            while(true)
            {
                if(strategy.ShowsCount) header.ShowCount(strategy.Answer.Count, strategy.Maximum);
                buttons.CanConfirm = strategy.CanConfirm;
                if(strategy.Row is { } cards)
                {
                    foreach(var item in row!.Show(cards)) item.Draggable = strategy.CanDragRow;
                }

                using var scope = input.Scope();
                strategy.Offer(scope);
                var (gesture, button) = await Next(scope, strategy.OfferDrops());
                if(button == PromptButton.Ok) return strategy.Answer.ToList();
                if(button == PromptButton.Cancel) return [];
                strategy.Take(gesture!);
                if(strategy.AnswersOnPick && strategy.Answer.Count > 0) return strategy.Answer.ToList();
            }
        }
        finally
        {
            strategy.End();
            buttons.ResetTexts();
            header.HideCount();
            row?.Clear();
        }
    }

    // The next gesture the scope or the drops allow, or a press of OK / Cancel, whichever comes first
    private async Task<(IGesture? Gesture, PromptButton? Button)> Next(InputScope scope, IReadOnlyList<CardOnCardDrop> drops)
    {
        foreach(var drop in drops) drop.Register();
        try
        {
            var button = buttons.NextPress();
            var first = await Task.WhenAny([ scope.Next(), button, ..drops.Select(drop => drop.Dropped) ]);
            return first == button ? (null, await button) : (await (Task<IGesture>)first, null);
        }
        finally
        {
            foreach(var drop in drops) drop.Dispose();
        }
    }
}
