using System;
using System.Collections.Generic;
using ArC.CardGames.Setup;

/// <summary>A <see cref="FieldSelectStrategy{TAnswer}"/> answering ArC's <see cref="Choosing{T}"/>, its picks in a CardSelection.</summary>
public abstract class PickingStrategy<T>(Choosing<T> question) : FieldSelectStrategy<T> where T : class
{
    protected Choosing<T> Question { get; } = question;
    protected CardSelection<T> Picked { get; } = new(question);
    protected bool AsksExactlyOne => Question.Minimum == 1 && Question.Maximum == 1;

    /// <summary>The picks changed, e.g. for a screen previewing what they do.</summary>
    public event Action? Changed
    {
        add => Picked.Changed += value;
        remove => Picked.Changed -= value;
    }

    public override string Prompt => Question.Prompt;
    public override bool CanCancel => Question.CanCancel;
    public override IReadOnlyList<T> Answer => Picked.Picks;
    public override int Maximum => Picked.Maximum;
    public override bool CanConfirm => Picked.CanConfirm;
}
