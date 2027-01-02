using System.Collections.Generic;
using ArC.CardGames.Components;

/// <summary>
/// One way to answer a question with a <see cref="FieldPicker"/>: what it offers on the field, and what a
/// gesture does to the answer. The picker shows the count, the row and the buttons as the strategy says, asks for
/// one gesture at a time, and answers with <see cref="Answer"/> on OK, or with nothing on Cancel.
/// </summary>
public abstract class FieldSelectStrategy<TAnswer>
{
    public abstract string Prompt { get; }
    /// <summary>The spaces asked about: a screen that enlarges the field shows their play areas.</summary>
    public abstract IReadOnlyList<ICardSpace> Spaces { get; }
    public abstract bool CanCancel { get; }
    /// <summary>What Cancel reads for this question (e.g. "No Block"); null for the screen's own text.</summary>
    public virtual string? DeclineText => null;

    /// <summary>What OK reads for this question (e.g. "Confirm"); null for the screen's own text.</summary>
    public virtual string? ConfirmText => null;

    /// <summary>What is answered so far, in the order given.</summary>
    public abstract IReadOnlyList<TAnswer> Answer { get; }
    public abstract int Maximum { get; }
    public abstract bool CanConfirm { get; }
    /// <summary>The first pick answers: no OK.</summary>
    public virtual bool AnswersOnPick => false;
    public virtual bool ShowsCount => true;

    /// <summary>The cards still in the row; null when the question has no row.</summary>
    public virtual IReadOnlyList<CardBase>? Row => null;
    public virtual bool CanDragRow => false;

    /// <summary>Allows on <paramref name="scope"/> what can be done now.</summary>
    public abstract void Offer(InputScope scope);
    /// <summary>The cards on the field a row card can be dropped on now (<see cref="DroppedOnCard"/>).</summary>
    public virtual IReadOnlyList<CardOnCardDrop> OfferDrops() => [];
    /// <summary>Does what <paramref name="gesture"/>, one of those offered, asks for.</summary>
    public abstract void Take(IGesture gesture);
    /// <summary>The question is over: takes any preview off the board.</summary>
    public virtual void End() {}
}
