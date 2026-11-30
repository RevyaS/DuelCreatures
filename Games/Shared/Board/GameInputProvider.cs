using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;

/// <summary>
/// An input provider with the game's input context and choices wired up: the game says how to make them
/// (<see cref="CreateInput"/>, <see cref="CreateChoices"/>), they're made once the play areas are known, and Choose,
/// Confirm and ChooseCards go to the choices first, the shared prompts after. The game then only maps phases and
/// windows to its strategies (<see cref="InputProvider{TSession, TPlayArea, TBoardView}.Act"/>).
/// </summary>
public abstract partial class GameInputProvider<TSession, TPlayArea, TBoardView, TInput> : InputProvider<TSession, TPlayArea, TBoardView>
    where TSession : GameSession
    where TPlayArea : PlayAreaBase
    where TBoardView : BoardView<TSession, TPlayArea>
    where TInput : class
{
    TInput? input;
    GameChoices? choices;

    /// <summary>What the game's strategies and prompts work with (made once the play areas are known).</summary>
    protected TInput Input => input ?? throw new InvalidOperationException($"{Name}: the input is made once the player is activated");
    /// <summary>The input, or null before the player is activated (e.g. for game events that can come earlier).</summary>
    protected TInput? InputOrNull => input;
    protected GameChoices Choices => choices ?? throw new InvalidOperationException($"{Name}: the choices are made once the player is activated");

    /// <summary>The game's input context (a GameInput), made once the play areas are known.</summary>
    protected abstract TInput CreateInput();
    /// <summary>The game's own answers to Choose and Confirm, working with <paramref name="input"/>.</summary>
    protected abstract GameChoices CreateChoices(TInput input);
    /// <summary>What else the game makes from the input (e.g. its prompts for windows).</summary>
    protected virtual void OnInputCreated(TInput input) {}

    protected sealed override void OnActivated()
    {
        input = CreateInput();
        choices = CreateChoices(input);
        OnInputCreated(input);
    }

    protected override async Task<IReadOnlyList<T>> Answer<T>(Choosing<T> question)
        => await Choices.TryChoose(question) ?? await base.Answer(question);

    protected override async Task<bool> AnswerConfirm(Confirmation question)
        => await Choices.TryConfirm(question) ?? await base.AnswerConfirm(question);

    protected override async Task<IReadOnlyList<CardBase>> ChooseCards(Choosing<CardBase> question)
        => await Choices.ChooseCards(question) ?? await base.ChooseCards(question);
}
