using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// The root of a game's session scene: builds the game with the human player (%InputProviderComponent) as player 1,
/// starts it, shows it, plays it to the end, gives the profile in use its tickets, then shows the result in
/// %GameOverDialog (inside %HUD). A game says only
/// who plays (<see cref="Build"/>: the decks, the opponent, the logger) and how to play again
/// (<see cref="PlayNextGame"/>, <see cref="DeckChoices"/>).
/// </summary>
public abstract partial class GameSessionScreen<TSession, TServices, TPlayArea, TBoardView, TInputProvider, TCard> : Control
    where TSession : GameSession
    where TPlayArea : PlayAreaBase
    where TBoardView : BoardView<TSession, TPlayArea>
    where TInputProvider : InputProvider<TSession, TPlayArea, TBoardView>
    where TCard : CardBase
{
    protected TInputProvider InputProviderComponent { get; private set; } = null!;
    Control HUD = null!;
    GameOverDialog GameOverDialog = null!;

    [Export] public BotDifficulty Difficulty { get; set; } = BotDifficulty.MASTER;

    public override async void _Ready()
    {
        InputProviderComponent = GetNode<TInputProvider>($"%{nameof(InputProviderComponent)}");
        HUD = GetNode<Control>($"%{nameof(HUD)}");
        GameOverDialog = GetNode<GameOverDialog>($"%{nameof(GameOverDialog)}");
        GameOverDialog.Initialize(PlayNextGame, DeckChoices);

        var (session, services) = Build(_ => InputProviderComponent);
        InputProviderComponent.SetEventBus(session.EventBus);
        await Play(session, services);
    }

    /// <summary>
    /// The game, with <paramref name="player"/> (the human) as player 1:
    /// <c>new XSessionBuilder().Player1(new(deck), player).Player2(opponentDeck, services =&gt; bot).Build()</c>.
    /// </summary>
    protected abstract SessionSetup<TSession, TServices> Build(System.Func<TServices, IPlayerInput> player);

    /// <summary>Starts another game the same way (the game over dialog's Play Next Game).</summary>
    protected abstract void PlayNextGame();

    /// <summary>The decks the game over dialog offers instead, each starting a game.</summary>
    protected abstract IEnumerable<ChoiceDialog.Choice> DeckChoices();

    /// <summary>The damage the player dealt, for the tickets of a lost game; none unless the game counts it.</summary>
    protected virtual int DamageDealt(TSession session, TServices services) => 0;

    /// <summary>Right after the game started (its board and decks exist; who goes first may not be decided yet), before it is shown: e.g. setting up a test position with a <c>BoardEditor</c>.</summary>
    protected virtual Task OnGameStarted(TSession session) => Task.CompletedTask;

    private async Task Play(TSession session, TServices services)
    {
        // Its board and decks exist once StartGame returns; it is done once the starting player is decided (the coin
        // flip's winner may be asked, the player on the turn order intro)
        var started = session.StartGame();
        await OnGameStarted(session);
        InputProviderComponent.Show(session, DataManager.Get(this).Sleeves.ForBoard<TCard>());
        await InputProviderComponent.ShowTurnOrder(started);

        if(!await SessionLoop.Run(session, InputProviderComponent.Presenter)) return;

        var winner = session.Winner();
        var playerWins = winner is not null && session.IsPlayAreaOf(InputProviderComponent.PlayArea, winner);
        GD.Print(playerWins ? "You won" : "You lose", ". Result ", session.Actions.End.Result);
        GameOverDialog.Set(playerWins, GiveTickets(Rewards.TicketsFor(playerWins, DamageDealt(session, services))));
        HUD.Show();
        var board = InputProviderComponent.Board;
        if(board.SoundOfResult(playerWins) is { } cue) board.Sfx.Play(cue, BoardSide.Player);
    }

    // Saved to the profile in use; null when none is
    private int? GiveTickets(int tickets)
    {
        var profiles = DataManager.Get(this).Profiles;
        if(profiles.Current is null) return null;
        profiles.AddTickets(tickets);
        return tickets;
    }
}
