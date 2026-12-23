using System;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;

/// <summary>
/// Who goes first, as the game starts: hears the coin flip (<see cref="Follow"/>), then shows it on the
/// <paramref name="intro"/> (<see cref="Show"/>). The winner's choice is ArC's GoFirstQuestion (<see cref="AskGoFirst"/>).
/// </summary>
public sealed class TurnOrder(TurnOrderIntro intro)
{
    TaskCompletionSource<PlayerProfile> coinFlipWinner = new();

    /// <summary>Waits for the coin flip of the game on <paramref name="eventBus"/>; call it before the game starts.</summary>
    public IDisposable Follow(EventBus eventBus)
    {
        coinFlipWinner = new();
        return eventBus.Subscribe<TurnOrderCoinFlippedEvent>(flipped => coinFlipWinner.TrySetResult(flipped.Winner));
    }

    /// <summary>
    /// The coin flip, the winner's choice (the player's, or waiting for the opponent's), then "Going First"/"Going Second".
    /// <paramref name="started"/> is the session's StartGame, done once the starting player is decided.
    /// </summary>
    public async Task Show(GameSession session, PlayAreaBase playArea, Task started)
    {
        // A game that fails before its coin flip fails here
        await Task.WhenAny(coinFlipWinner.Task, started);
        if(!coinFlipWinner.Task.IsCompleted)
        {
            await started;
            throw new InvalidOperationException("The game started without a coin flip (TurnOrderCoinFlippedEvent); was SetEventBus called before StartGame?");
        }
        bool IsPlayers(PlayerProfile profile) => ReferenceEquals(session.PlayAreaOf(profile), playArea);
        await intro.Play(IsPlayers(coinFlipWinner.Task.Result), started, () => IsPlayers(session.StartingPlayer));
        await started;
    }

    /// <summary>The player won the coin flip: whether they go first, asked once the coin has landed.</summary>
    public Task<bool> AskGoFirst() => intro.AskGoFirst();
}
