using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// A question answered by picking how a card goes (e.g. Summon or Set, Attack or Defense Position): the %Prompt over the
/// %Options, one <see cref="OptionScene"/> per answer showing the card as it would be. A panel in the middle of the
/// screen (%Panel); a tap outside it cancels, when the question may be cancelled.
/// </summary>
public partial class CardChoicePanel : Control
{
    /// <summary>Each option's card size, as a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")] public float CardScale { get; set; } = 0.35f;
    /// <summary>The scene shown per answer; its root is a CardChoiceOption.</summary>
    [Export] public PackedScene OptionScene { get; set; } = null!;

    Label prompt = null!;
    Container options = null!;
    Control panel = null!;
    TaskCompletionSource<int?>? answer;
    bool canCancel;

    public override void _Ready()
    {
        prompt = GetNode<Label>("%Prompt");
        options = GetNode<Container>("%Options");
        panel = GetNode<Control>("%Panel");
        Hide();
    }

    /// <summary>
    /// Asks <paramref name="question"/> about <paramref name="card"/>: the choice tapped, or null when the player taps
    /// outside the panel (only if <paramref name="cancellable"/>). <paramref name="sleeve"/> is the back a face-down card shows.
    /// </summary>
    public async Task<CardChoice<T>?> Choose<T>(CardBase card, string question, IReadOnlyList<CardChoice<T>> choices, bool cancellable, SleeveInfo? sleeve = null)
    {
        prompt.Text = question;
        canCancel = cancellable;
        answer = new TaskCompletionSource<int?>();
        for(int i = 0; i < choices.Count; i++)
        {
            var option = OptionScene.Instantiate<CardChoiceOption>();
            options.AddChild(option);
            option.Show(card, choices[i], CardScale, sleeve);
            int index = i;
            option.Pressed += () => answer.TrySetResult(index);
        }
        Show();
        MoveToFront();
        FitPanel();
        try
        {
            return await answer.Task is { } picked ? choices[picked] : null;
        }
        finally
        {
            Hide();
            // Out of the tree now, so the next question's panel doesn't count them
            foreach(var option in options.GetChildren())
            {
                options.RemoveChild(option);
                option.QueueFree();
            }
            answer = null;
        }
    }

    // A container grows with its content but never shrinks back, and wrapped labels settle their height a frame or two
    // later: while shown, the panel is kept at its content's size, in the middle of the screen
    public override void _Process(double delta)
    {
        if(Visible && panel.Size != panel.GetCombinedMinimumSize()) FitPanel();
    }

    private void FitPanel()
    {
        panel.Size = Vector2.Zero;
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center, LayoutPresetMode.Minsize);
    }

    // A tap outside the panel (the panel and its options take their own)
    public override void _GuiInput(InputEvent e)
    {
        if(!ZoneInput.IsClick(e)) return;
        AcceptEvent();
        if(canCancel) answer?.TrySetResult(null);
    }
}
