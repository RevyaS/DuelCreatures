using System;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// Shows every die roll (ArC's DieRolled), the player's and the opponent's, in step with the board: the panel pops up,
/// the %Face flickers through random faces for <see cref="RollTime"/>, lands on the result with a bounce, stays
/// <see cref="HoldTime"/>, then hides; the board waits meanwhile. %Roller says who rolled. Laid out in
/// DiceRollPanel.tscn; the input provider binds it (<see cref="Bind"/>) when the game is shown.
/// </summary>
public partial class DiceRollPanel : Control
{
    /// <summary>Seconds the die tumbles before it lands.</summary>
    [Export] public float RollTime { get; set; } = 0.9f;
    /// <summary>Seconds between two faces while it tumbles.</summary>
    [Export] public float FlickerInterval { get; set; } = 0.07f;
    /// <summary>Seconds the result stays shown.</summary>
    [Export] public float HoldTime { get; set; } = 1.0f;
    /// <summary>How big the face grows as it lands, before settling back.</summary>
    [Export] public float LandScale { get; set; } = 1.4f;
    /// <summary>Seconds of the landing bounce.</summary>
    [Export] public float LandTime { get; set; } = 0.25f;
    /// <summary>Who rolled, when it's the player: {0} is the die's number of sides.</summary>
    [Export] public string PlayerRollsText { get; set; } = "You roll a d{0}";
    /// <summary>Who rolled, when it's the opponent: {0} is the die's number of sides.</summary>
    [Export] public string OpponentRollsText { get; set; } = "Opponent rolls a d{0}";
    /// <summary>A tumbling face's colour; the result shows in the label's own.</summary>
    [Export] public Color TumblingTint { get; set; } = new(1, 1, 1, 0.6f);

    Label face = null!, roller = null!;
    IDisposable? subscription;
    readonly Random random = new();

    public override void _Ready()
    {
        face = GetNode<Label>("%Face");
        roller = GetNode<Label>("%Roller");
        MouseFilter = MouseFilterEnum.Ignore;
        Hide();
    }

    /// <summary>Shows the rolls of <paramref name="session"/>; the player's are those of <paramref name="playArea"/>'s owner.</summary>
    public void Bind(GameSession session, PlayAreaBase playArea, PresentationContext presentation)
    {
        subscription?.Dispose();
        subscription = session.EventBus.Subscribe<DieRolled>(rolled =>
        {
            var mine = ReferenceEquals(session.PlayAreaOf(rolled.Roll.Player), playArea);
            presentation.Present(() => Roll(rolled.Roll.Sides, rolled.Result, mine));
        });
    }

    private async Task Roll(int sides, int result, bool mine)
    {
        roller.Text = string.Format(mine ? PlayerRollsText : OpponentRollsText, sides);
        face.PivotOffset = face.Size / 2;
        face.Scale = Vector2.One;
        face.SelfModulate = TumblingTint;
        Show();
        MoveToFront();

        for(var elapsed = 0f; elapsed < RollTime; elapsed += FlickerInterval)
        {
            face.Text = random.Next(1, sides + 1).ToString();
            await Wait(FlickerInterval);
        }

        face.Text = result.ToString();
        face.SelfModulate = Colors.White;
        face.PivotOffset = face.Size / 2;
        var land = CreateTween();
        land.TweenProperty(face, "scale", Vector2.One * LandScale, LandTime / 2).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        land.TweenProperty(face, "scale", Vector2.One, LandTime / 2).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        await ToSignal(land, Tween.SignalName.Finished);
        await Wait(HoldTime);
        Hide();
    }

    private SignalAwaiter Wait(float seconds) => ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    public override void _ExitTree()
    {
        subscription?.Dispose();
        subscription = null;
    }
}
