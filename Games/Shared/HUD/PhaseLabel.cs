using System;
using ArC.CardGames;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Shows which phase it is, for any game: it binds a GameSession (found by ArcDriver.BindAll) and shows each
/// PhaseStarted in step with the board (through the PresentationContext an ancestor provides). Whose turn it is:
/// <see cref="TurnLabel"/>, or put one of these in each play area scene with <see cref="OnlyOnItsAreasTurn"/>, so
/// the phase shows on the side of whoever is playing.
/// </summary>
[GlobalClass]
public partial class PhaseLabel : Label, IBindable<GameSession>
{
    /// <summary>
    /// Inside a play area scene: shown only while it's that play area's player's turn (found through the ArcDriver an
    /// ancestor provides), hidden otherwise.
    /// </summary>
    [Export] public bool OnlyOnItsAreasTurn { get; set; }

    readonly WhileInTree following = new();

    public void Bind(GameSession session)
    {
        var presentation = this.DependOn<PresentationContext>();
        var side = OnlyOnItsAreasTurn ? SideOfItsArea() : (BoardSide?)null;
        if(side is not null) Visible = false;

        following.Follow(this, session.EventBus.Subscribe<PhaseStartedEvent>(started =>
        {
            var text = PhaseNames.Of(started.Phase, session);
            var shown = side is null || session.SideOf(started.TurnPlayer) == side;
            presentation.Present(() =>
            {
                Text = text;
                Visible = shown;
            });
        }));
    }

    // The side of the play area this label is in
    private BoardSide SideOfItsArea()
    {
        var driver = this.DependOn<ArcDriver>();
        var area = driver.AreaHolding(this)
            ?? throw new InvalidOperationException($"{GetPath()}: {nameof(OnlyOnItsAreasTurn)} needs the label inside a play area scene");
        return driver.SideOf(area);
    }
}
