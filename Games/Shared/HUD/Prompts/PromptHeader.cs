using System;
using Godot;

/// <summary>
/// What an input view asks: the hint (%Hint), while cards are picked, how many of how many (%Counter, e.g.
/// "2 / 3"), and at the mulligan whether the player goes first or second (%TurnOrder). Laid out in PromptHeader.tscn;
/// the wordings are exported.
/// </summary>
[Tool]
public partial class PromptHeader : Control
{
    /// <summary>The counter: {0} is how many are picked, {1} the most that may be.</summary>
    [Export] public string CounterFormat { get; set { field = value; RenderSample(); } } = "{0} / {1}";

    /// <summary>The turn order note for the player who goes first.</summary>
    [Export] public string GoingFirstText { get; set { field = value; RenderSample(); } } = "Going 1st";
    /// <summary>The turn order note for the player who goes second.</summary>
    [Export] public string GoingSecondText { get; set { field = value; RenderSample(); } } = "Going 2nd";

    /// <summary>Editor only: what it asks there.</summary>
    [ExportGroup("Editor preview")]
    [Export] public string SampleHint { get; set { field = value; RenderSample(); } } = "Choose up to 3 cards";
    [Export] public int SamplePicked { get; set { field = value; RenderSample(); } } = 2;
    [Export] public int SampleMaximum { get; set { field = value; RenderSample(); } } = 3;
    /// <summary>Editor only: the turn order note reads "Going 2nd" instead.</summary>
    [Export] public bool SampleGoesSecond { get; set { field = value; RenderSample(); } }

    public override void _Ready()
    {
        RenderSample();
        if(Engine.IsEditorHint()) return;
        // The scene may have been saved with the sample showing
        Hint = string.Empty;
        HideCount();
        ShowTurnOrder(null);
    }

    private void RenderSample()
    {
        if(!EditorSample.Shows(this)) return;
        Hint = SampleHint;
        ShowCount(SamplePicked, SampleMaximum);
        ShowTurnOrder(!SampleGoesSecond);
    }

    Label? hint, counter, turnOrder;
    Label TurnOrderLabel => turnOrder ??= GetNode<Label>("%TurnOrder");
    Label HintLabel => hint ??= GetNode<Label>("%Hint");
    Label CounterLabel => counter ??= GetNode<Label>("%Counter");
    Action? unfollow;

    public string Hint
    {
        get => HintLabel.Text;
        set => HintLabel.Text = value;
    }

    public void ShowCount(int picked, int maximum)
    {
        CounterLabel.Text = string.Format(CounterFormat, picked, maximum);
        CounterLabel.Show();
    }

    /// <summary>Shows whether the player goes first (<paramref name="goesFirst"/>) or second; null hides it.</summary>
    public void ShowTurnOrder(bool? goesFirst)
    {
        TurnOrderLabel.Visible = goesFirst is not null;
        TurnOrderLabel.Text = goesFirst == true ? GoingFirstText : GoingSecondText;
    }

    public void HideCount()
    {
        unfollow?.Invoke();
        unfollow = null;
        CounterLabel.Hide();
    }

    /// <summary>Counts <paramref name="selection"/>'s picks as they're made, until <see cref="HideCount"/> or another Follow.</summary>
    public void ListenToUpdates<T>(CardSelection<T> selection) where T : class
    {
        HideCount();
        void Update() => ShowCount(selection.Count, selection.Maximum);
        selection.Changed += Update;
        unfollow = () => selection.Changed -= Update;
        Update();
    }

    public override void _ExitTree() => HideCount();
}
