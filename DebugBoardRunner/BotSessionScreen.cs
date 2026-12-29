using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Debug only: two bots play a whole game on the game's real input provider scene (%InputProviderComponent), to watch
/// how it's shown. Nothing asks the provider for input; it only shows the game (tapping a card shows its details, tapping
/// a listing zone lists it). Warns about anything in the play areas that changes size (LayoutWatch). A game says only
/// which bots play (<see cref="Build"/>). Run the scene with F6.
/// Few type parameters, for the same reason as GameSessionScreen.
/// </summary>
public abstract partial class BotSessionScreen<TSession, TPlayArea, TBoardView, TInputProvider> : Control
    where TSession : GameSession
    where TPlayArea : PlayAreaBase
    where TBoardView : BoardView<TSession, TPlayArea>
    where TInputProvider : InputProvider<TSession, TPlayArea, TBoardView>
{
    /// <summary>Both hands show their cards, to check what a bot does with its hand; off shows the board as in a real game.</summary>
    [Export] public bool ShowHands { get; set; } = true;

    protected TInputProvider InputProviderComponent { get; private set; } = null!;

    public override async void _Ready()
    {
        InputProviderComponent = GetNode<TInputProvider>($"%{nameof(InputProviderComponent)}");
        await Play(Build());
    }

    /// <summary>The game, a bot playing each side: <c>new XSessionBuilder().Player1(deck, services =&gt; bot1).Player2(deck, services =&gt; bot2).Build().Session</c>.</summary>
    protected abstract TSession Build();

    /// <summary>The sleeves of the game's cards on the board: <c>BoardSleeves.Defaults&lt;XCard&gt;()</c>.</summary>
    protected abstract BoardSleeves Sleeves { get; }

    private async Task Play(TSession session)
    {
        await session.StartGame();
        if(ShowHands)
        {
            foreach(var hand in new[] { "%PlayerHand", "%OppHand" })
            {
                var view = InputProviderComponent.Board.GetNode<ZoneView>(hand);
                view.AlwaysShowCards = true;
                // A folded one opens with a tap
                if(view.GetParent() is FoldingHand folding) folding.AlwaysFolded = false;
            }
        }
        // After StartGame: the game's board and decks exist from here on
        InputProviderComponent.Show(session, Sleeves);

        // The play areas must keep their size: warn about anything in them that changes size
        var board = InputProviderComponent.Board;
        LayoutWatch.Watch(this, board.GetNode<Control>("%Player1Area"), board.GetNode<Control>("%Player2Area"));

        if(!await SessionLoop.Run(session, InputProviderComponent.Presenter)) return;

        var winner = session.Winner();
        var side = winner is null ? "nobody" : session.IsPlayAreaOf(InputProviderComponent.PlayArea, winner) ? "player 1" : "player 2";
        GD.Print($"Bot game over: {side} won ({session.Actions.End.Result}), turn {session.TurnCount}");
    }
}
