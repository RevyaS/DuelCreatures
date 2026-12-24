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

    readonly WhileInTree following = new();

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
        following.Follow(this, session.EventBus.Subscribe<PhaseStartedEvent>(started =>
        {
            var text = session.SideOf(started.TurnPlayer) == BoardSide.Player ? PlayerTurnText : OpponentTurnText;
            presentation.Present(() => Text = text);
        }));
    }
}
