using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// A question answered by picking how a card goes (e.g. Summon or Set, Attack or Defense Position): the %Prompt over the
/// %Options, one <see cref="OptionScene"/> per answer showing the card as it would be, or options of the asker's own (<see cref="ChooseOption"/>). A panel in the middle of the
/// screen (%Panel); a tap outside it cancels, when the question may be cancelled.
/// </summary>
[Tool]
public partial class CardChoicePanel : Control
{
    /// <summary>Each option's card size, as a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")] public float CardScale { get; set { field = value; Preview(); } } = 0.35f;
    /// <summary>The scene shown per answer; its root is a CardChoiceOption.</summary>
    [Export] public PackedScene OptionScene { get; set { field = value; Preview(); } } = null!;

    /// <summary>Editor only: how many options to show, upright and sideways in turn; never shown in a game.</summary>
    [ExportGroup("Editor preview")]
    [Export(PropertyHint.Range, "0, 4, 1")] public int PreviewOptions { get; set { field = value; Preview(); } } = 2;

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
        if(Engine.IsEditorHint())
        {
            Preview();
            return;
        }
        Hide();
    }

    // The options have no owner, so they're never saved into the scene
    private void Preview()
    {
        // Only in its own scene: over a board it would be in the way
        if(!Engine.IsEditorHint() || !IsNodeReady() || !GetTree().EditedSceneRoot.IsSame(this)) return;
        var holder = GetNode<Container>("%Options");
        foreach(var option in holder.GetChildren())
        {
            if(option.Owner is null) option.Free();
        }
        if(OptionScene is null) return;
        for(int i = 0; i < PreviewOptions; i++)
        {
            var option = OptionScene.Instantiate<CardChoiceOption>();
            option.CardScale = CardScale;
            option.Preview(i % 2 == 0 ? "Attack" : "Defense", lying: i % 2 == 1);
            holder.AddChild(option);
        }
    }

    /// <summary>
    /// Asks <paramref name="question"/> about <paramref name="card"/>: the choice tapped, or null when the player taps
    /// outside the panel (only if <paramref name="cancellable"/>). <paramref name="sleeve"/> is the back a face-down card shows.
    /// </summary>
    public async Task<CardChoice<T>?> Choose<T>(CardBase card, string question, IReadOnlyList<CardChoice<T>> choices, bool cancellable, SleeveInfo? sleeve = null)
    {
        var shown = choices.Select(_ =>
        {
            var option = OptionScene.Instantiate<CardChoiceOption>();
            option.CardScale = CardScale;
            return option;
        }).ToList();
        // On the panel once asked: only then can they show their card
        var asked = ChooseOption(question, shown, cancellable);
        for(int i = 0; i < choices.Count; i++) shown[i].Show(card, choices[i], sleeve);
        return await asked is { } picked ? choices[picked] : null;
    }

    /// <summary>
    /// Asks <paramref name="question"/> with <paramref name="shown"/> as its options, which the panel frees after: the index of the one
    /// tapped, or null when the player taps outside the panel (only if <paramref name="cancellable"/>).
    /// </summary>
    public async Task<int?> ChooseOption<TOption>(string question, IReadOnlyList<TOption> shown, bool cancellable) where TOption : Control, IChoiceOption
    {
        prompt.Text = question;
        canCancel = cancellable;
        answer = new TaskCompletionSource<int?>();
        for(int i = 0; i < shown.Count; i++)
        {
            options.AddChild(shown[i]);
            int index = i;
            shown[i].Pressed += () => answer?.TrySetResult(index);
        }
        Show();
        MoveToFront();
        FitPanel();
        try
        {
            return await answer.Task;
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
        if(Engine.IsEditorHint()) return;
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
