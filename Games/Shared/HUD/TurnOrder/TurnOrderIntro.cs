using System;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Who goes first, shown before the first turn, over the board: the %CoinFlip lands on the winner's side (%Outcome says
/// who won). Where the winner chooses, the player who won picks %GoFirst or %GoSecond (<see cref="AskGoFirst"/>); the
/// player who lost waits (%Waiting) until the opponent has chosen. Then the %Backdrop and the coin go, %TurnOrder says
/// "Going First"/"Going Second" at the bottom for <see cref="HoldTime"/> and everything fades out. The input provider
/// runs it (<see cref="Play"/>) once the game is shown; ArC decides everything, this only shows it.
/// Laid out in TurnOrderIntro.tscn.
/// </summary>
public partial class TurnOrderIntro : Control
{
    /// <summary>The side the coin lands on when the player wins it; the other side is the opponent's.</summary>
    [Export] public CoinSide PlayerSide { get; set; } = CoinSide.Heads;
    [Export] public string PlayerWonText { get; set; } = "You won the coin flip";
    [Export] public string OpponentWonText { get; set; } = "Your opponent won the coin flip";
    [Export] public string GoingFirstText { get; set; } = "Going First";
    [Export] public string GoingSecondText { get; set; } = "Going Second";
    /// <summary>Seconds the coin flip's outcome shows before the game goes on (the choice, or who goes first).</summary>
    [Export] public float OutcomeTime { get; set; } = 0.8f;
    /// <summary>Seconds "Going First"/"Going Second" stays before it fades.</summary>
    [Export] public float HoldTime { get; set; } = 3f;
    /// <summary>Seconds of the fade out.</summary>
    [Export] public float FadeTime { get; set; } = 1f;
    /// <summary>Seconds the backdrop and the coin take to go once the turn order is known.</summary>
    [Export] public float ClearTime { get; set; } = 0.3f;

    Control backdrop = null!, choice = null!, waiting = null!;
    CoinFlip coinFlip = null!;
    Label outcome = null!, turnOrder = null!;
    Button goFirst = null!, goSecond = null!;
    // Done once the coin has landed and its outcome was shown: the winner may choose from then on
    TaskCompletionSource landed = new();

    public override void _Ready()
    {
        backdrop = GetNode<Control>("%Backdrop");
        coinFlip = GetNode<CoinFlip>("%CoinFlip");
        outcome = GetNode<Label>("%Outcome");
        choice = GetNode<Control>("%Choice");
        goFirst = GetNode<Button>("%GoFirst");
        goSecond = GetNode<Button>("%GoSecond");
        waiting = GetNode<Control>("%Waiting");
        turnOrder = GetNode<Label>("%TurnOrder");
        Hide();
    }

    /// <summary>
    /// Shows the coin flip (<paramref name="playerWon"/>), waits until the turn order is decided (<paramref name="decided"/>:
    /// the winner's choice, the player's through <see cref="AskGoFirst"/>), then shows whether the player goes first
    /// (<paramref name="playerGoesFirst"/>, read once decided) and fades out.
    /// </summary>
    public async Task Play(bool playerWon, Task decided, Func<bool> playerGoesFirst)
    {
        Modulate = Colors.White;
        backdrop.Modulate = Colors.White;
        backdrop.Show();
        coinFlip.Modulate = Colors.White;
        coinFlip.Show();
        coinFlip.ShowSide(PlayerSide);
        outcome.Hide();
        choice.Hide();
        waiting.Hide();
        turnOrder.Hide();
        Show();
        MoveToFront();

        var side = playerWon ? PlayerSide : Other(PlayerSide);
        await coinFlip.Flip(side);
        outcome.Text = playerWon ? PlayerWonText : OpponentWonText;
        outcome.Show();
        await Wait(OutcomeTime);
        landed.TrySetResult();

        if(!decided.IsCompleted && !playerWon) waiting.Show();
        await decided;
        waiting.Hide();

        // The board shows again; only the turn order stays
        var clear = CreateTween().SetParallel();
        clear.TweenProperty(backdrop, "modulate:a", 0f, ClearTime);
        clear.TweenProperty(coinFlip, "modulate:a", 0f, ClearTime);
        clear.TweenProperty(outcome, "modulate:a", 0f, ClearTime);
        await ToSignal(clear, Tween.SignalName.Finished);
        outcome.Modulate = Colors.White;
        outcome.Hide();
        coinFlip.Hide();
        backdrop.Hide();

        turnOrder.Text = playerGoesFirst() ? GoingFirstText : GoingSecondText;
        turnOrder.Show();
        await Wait(HoldTime);
        var fade = CreateTween();
        fade.TweenProperty(this, "modulate:a", 0f, FadeTime).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
        await ToSignal(fade, Tween.SignalName.Finished);
        Hide();
        Modulate = Colors.White;
        landed = new();
    }

    /// <summary>The player won the coin flip: whether they go first, picked once the coin has landed.</summary>
    public async Task<bool> AskGoFirst()
    {
        await landed.Task;
        var picked = new TaskCompletionSource<bool>();
        void First() => picked.TrySetResult(true);
        void Second() => picked.TrySetResult(false);
        goFirst.Pressed += First;
        goSecond.Pressed += Second;
        choice.Show();
        try
        {
            return await picked.Task;
        }
        finally
        {
            goFirst.Pressed -= First;
            goSecond.Pressed -= Second;
            choice.Hide();
        }
    }

    private static CoinSide Other(CoinSide side) => side == CoinSide.Heads ? CoinSide.Tails : CoinSide.Heads;

    private SignalAwaiter Wait(float seconds) => ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
