using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// A game's own answers to Choose and Confirm. Each returns null for a question the game leaves to the shared prompts
/// (InputProvider answers it by its shape), so a game overrides only the questions it answers its own way.
/// </summary>
public abstract class GameChoices
{
    /// <summary>The game's answer to <paramref name="question"/>, or null for the shared prompts.</summary>
    public virtual Task<IReadOnlyList<T>?> TryChoose<T>(Choosing<T> question) => Task.FromResult<IReadOnlyList<T>?>(null);

    /// <summary>The game's answer to "Yes or No?", or null for the shared prompts.</summary>
    public virtual Task<bool?> TryConfirm(Confirmation question) => Task.FromResult<bool?>(null);

    /// <summary>Cards to pick (the game's card selection), or null when the game picks no cards yet.</summary>
    public virtual Task<IReadOnlyList<CardBase>?> ChooseCards(Choosing<CardBase> question) => Task.FromResult<IReadOnlyList<CardBase>?>(null);
}
