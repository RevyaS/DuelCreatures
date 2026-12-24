using System;
using System.Collections.Generic;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// What a part of the card details may do with the card it shows, from the IActivationGate an ancestor provides: nothing
/// when none does (read-only) or while one skill is in focus. The part is told whenever that changes, for as long as it's
/// in the tree.
/// </summary>
public sealed class DetailActivations
{
    readonly WhileInTree following = new();
    IActivationGate? gate;
    CardDetail? detail;

    /// <summary>Whether the details can do anything at all; if not, they only read.</summary>
    public bool Available => gate is not null;

    /// <summary>Follows what can be done with <paramref name="shown"/>, in place of the card before; <paramref name="changed"/> is called on every change after this.</summary>
    public void Follow(Node part, CardDetail shown, Action changed)
    {
        // Before the new gate is set: ending the one before clears it
        following.End();
        if(shown.IsFocused || ActivationGates.ProvidedTo(part) is not { } provided) return;
        detail = shown;
        gate = provided;
        provided.Changed += changed;
        following.Follow(part, new Disposable(() =>
        {
            provided.Changed -= changed;
            gate = null;
            detail = null;
        }));
    }

    public bool CanActivate(ISkill skill) => gate is not null && detail is not null && gate.CanActivate(detail.Card, detail.From, skill);

    /// <summary>Activates <paramref name="skill"/>; nothing if it can't be any more.</summary>
    public void Activate(ISkill skill)
    {
        if(CanActivate(skill)) gate!.Activate(detail!.Card, detail.From, skill);
    }

    /// <summary>The commands offered for the card now.</summary>
    public IReadOnlyList<CardCommand> Commands => gate is not null && detail is not null ? gate.CommandsFor(detail.Card, detail.From) : [];

    public void Invoke(CardCommand command)
    {
        if(gate is not null && detail is not null) gate.Invoke(detail.Card, detail.From, command);
    }
}
