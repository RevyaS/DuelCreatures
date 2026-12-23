using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>The plain prompt strategies fall back to: a choice from a list of buttons.</summary>
public static class Prompts
{
    public sealed record Option<T>(string Label, T Value, bool Enabled = true);

    /// <summary>
    /// One of <paramref name="options"/>, from a ChoiceDialog under <paramref name="parent"/>. Closing the dialog
    /// without choosing opens it again: the game is waiting for an answer.
    /// </summary>
    public static async Task<T> Choose<T>(Node parent, string title, IReadOnlyList<Option<T>> options)
    {
        if(options.Count == 0) throw new ArgumentException($"Nothing to choose from for \"{title}\"", nameof(options));
        while(true)
        {
            var chosen = new TaskCompletionSource<Option<T>?>();
            var dialog = ChoiceDialog.Show(parent, title,
                options.Select(option => new ChoiceDialog.Choice(option.Label, () => chosen.TrySetResult(option), !option.Enabled)));
            dialog.VisibilityChanged += () =>
            {
                // Deferred: picking a choice hides the dialog before it runs the choice, which must win
                if(!dialog.Visible) Callable.From(() => chosen.TrySetResult(null)).CallDeferred();
            };
            if(await chosen.Task is { } option) return option.Value;
        }
    }

    /// <summary>A type or enum name in words: "ActivateEffectsOnField" -> "Activate Effects On Field".</summary>
    public static string Words(string name) => System.Text.RegularExpressions.Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])", " ");
}
