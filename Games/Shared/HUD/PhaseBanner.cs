using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// The phase being played, in the turn player's colour, so one is enough for both players: as a phase starts its name
/// slides in, taking the last one's place, and what the phase does waits for it. For any game: it binds a GameSession
/// (found by ArcDriver.BindAll) and is played through the PresentationContext an ancestor provides. For a plain label
/// per player: <see cref="PhaseLabel"/>.
/// </summary>
[Tool]
public partial class PhaseBanner : Label, IBindable<GameSession>
{
    /// <summary>The glow around the name in this screen's player's turn.</summary>
    [Export] public Color PlayerGlow { get; set { field = value; RenderSample(); } } = new(0f, 0.85f, 0.95f);
    [Export] public Color OpponentGlow { get; set { field = value; RenderSample(); } } = new(0.95f, 0.12f, 0.2f);
    [Export] public bool UpperCase { get; set { field = value; RenderSample(); } } = true;

    /// <summary>Seconds the last phase's name takes to slide out, and the new one's to slide in.</summary>
    [ExportGroup("Timing")]
    [Export(PropertyHint.Range, "0, 2, 0.05, or_greater")] public float SlideOutTime { get; set; } = 0.12f;
    [Export(PropertyHint.Range, "0, 2, 0.05, or_greater")] public float SlideInTime { get; set; } = 0.18f;
    /// <summary>Seconds the game still waits once the name is in, to read it.</summary>
    [Export(PropertyHint.Range, "0, 2, 0.05, or_greater")] public float ReadTime { get; set; } = 0.3f;
    /// <summary>How far it slides, as a ratio of the label's width.</summary>
    [Export(PropertyHint.Range, "0, 1, 0.05")] public float SlideDistance { get; set; } = 0.15f;

    /// <summary>Editor only: the phase shown there, and whose turn it is.</summary>
    [ExportGroup("Editor preview")]
    [Export] public string SamplePhase { get; set { field = value; RenderSample(); } } = "Main Phase";
    [Export] public bool SampleOpponentTurn { get; set { field = value; RenderSample(); } }
    [ExportToolButton("Play")] private Callable PlaySample => Callable.From(() => { _ = Play(SamplePhase, SampleOpponentTurn); });

    IDisposable? subscription;
    Tween? playing;
    float? restingX;

    public override void _Ready()
    {
        RenderSample();
        if(!Engine.IsEditorHint()) Hide();
    }

    public void Bind(GameSession session)
    {
        var presentation = this.DependOn<PresentationContext>();
        var player1 = session.Game.Profiles.First();
        subscription?.Dispose();
        subscription = session.EventBus.Subscribe<PhaseStartedEvent>(started =>
        {
            // Setting up the game isn't part of a turn
            if(started.Phase is ShufflePhase or MulliganPhase) return;
            var name = PhaseNames.Of(started.Phase, session);
            var opponent = !started.TurnPlayer.IsSame(player1);
            presentation.Present(() =>
            {
                if(Presenter.Animates(opponent ? BoardSide.Opponent : BoardSide.Player)) return Play(name, opponent);
                Render(name, opponent);
                Show();
                return Task.CompletedTask;
            });
        });
    }

    /// <summary>Slides <paramref name="phase"/> in, in place of the one shown; done once there was time to read it.</summary>
    public async Task Play(string phase, bool opponentTurn)
    {
        if(!IsInsideTree()) return;
        playing?.Kill();
        var rest = restingX ??= Position.X;
        var slide = Size.X * SlideDistance;
        var slideOut = Visible ? SlideOutTime : 0;

        var tween = playing = CreateTween();
        if(slideOut > 0)
        {
            tween.TweenProperty(this, "position:x", rest + slide, slideOut).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
            tween.Parallel().TweenProperty(this, "modulate", Colors.Transparent, slideOut);
            tween.TweenCallback(Callable.From(Enter));
        }
        else Enter();
        tween.TweenProperty(this, "position:x", rest, SlideInTime).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(this, "modulate", Colors.White, SlideInTime);
        // A timer rather than the tween's own signal: that never comes when the tween is killed or the board closes
        await ToSignal(GetTree().CreateTimer(slideOut + SlideInTime + ReadTime), SceneTreeTimer.SignalName.Timeout);

        void Enter()
        {
            Render(phase, opponentTurn);
            Position = Position with { X = rest - slide };
            Modulate = Colors.Transparent;
            Show();
        }
    }

    private void RenderSample()
    {
        if(EditorSample.Shows(this)) Render(SamplePhase, SampleOpponentTurn);
    }

    private void Render(string phase, bool opponentTurn)
    {
        Text = UpperCase ? phase.ToUpperInvariant() : phase;
        AddThemeColorOverride("font_outline_color", opponentTurn ? OpponentGlow : PlayerGlow);
    }

    public override void _ExitTree()
    {
        subscription?.Dispose();
        subscription = null;
    }
}
