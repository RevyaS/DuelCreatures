using System;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// Shows whose turn it is, for any two player game: it binds a GameSession (found by ArcDriver.BindAll) and updates
/// on each PhaseStarted, in step with the board (through the PresentationContext an ancestor provides). Player 1 is the
/// one playing on this screen.
/// </summary>
[Tool]
public partial class TurnLabel : Label, IBindable<GameSession>
{
    [Export] public string PlayerTurnText { get; set { field = value; RenderSample(); } } = "Your Turn";
    [Export] public string OpponentTurnText { get; set { field = value; RenderSample(); } } = "Opponent Turn";

    /// <summary>Editor only: shows the opponent's turn.</summary>
    [ExportGroup("Editor preview")]
    [Export] public bool SampleOpponentTurn { get; set { field = value; RenderSample(); } }

    IDisposable? subscription;

    public override void _Ready()
    {
        RenderSample();
        // Nobody's turn until the first phase
        if(!Engine.IsEditorHint()) Text = string.Empty;
    }

    private void RenderSample()
    {
        if(EditorSample.Shows(this)) Text = SampleOpponentTurn ? OpponentTurnText : PlayerTurnText;
    }

    public void Bind(GameSession session)
    {
        var presentation = this.DependOn<PresentationContext>();
        var player1 = session.Game.Profiles.First();
        subscription?.Dispose();
        subscription = session.EventBus.Subscribe<PhaseStartedEvent>(started =>
        {
            var text = started.TurnPlayer.IsSame(player1) ? PlayerTurnText : OpponentTurnText;
            presentation.Present(() => Text = text);
        });
    }

    public override void _ExitTree()
    {
        subscription?.Dispose();
        subscription = null;
    }
}
