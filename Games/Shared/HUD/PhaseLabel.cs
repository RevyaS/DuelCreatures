using System;
using ArC.CardGames;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Shows which phase it is, for any game: it binds a GameSession (found by ArcDriver.BindAll) and shows each
/// PhaseStarted in step with the board (through the PresentationContext an ancestor provides). To show
/// whose turn it is too, put one in each play area scene with <see cref="OnlyOnItsAreasTurn"/>: the phase then shows on
/// the side of whoever is playing.
/// </summary>
[GlobalClass]
public partial class PhaseLabel : Label, IBindable<GameSession>
{
    /// <summary>
    /// Inside a play area scene: shown only while it's that play area's player's turn (found through the ArcDriver an
    /// ancestor provides), hidden otherwise.
    /// </summary>
    [Export] public bool OnlyOnItsAreasTurn { get; set; }

    /// <summary>The text's colour in each player's turn, to tell them apart where one label shows both.</summary>
    [Export] public Color PlayerColor { get; set; } = Colors.White;
    [Export] public Color OpponentColor { get; set; } = Colors.White;

    readonly WhileInTree following = new();

    public void Bind(GameSession session)
    {
        var presentation = this.DependOn<PresentationContext>();
        var side = OnlyOnItsAreasTurn ? this.DependOn<ArcDriver>().SideHolding(this) : (BoardSide?)null;
        if(side is not null) Visible = false;

        following.Follow(this, session.EventBus.Subscribe<PhaseStartedEvent>(started =>
        {
            var text = PhaseNames.Of(started.Phase, session);
            var turnSide = session.SideOf(started.TurnPlayer);
            var shown = side is null || turnSide == side;
            presentation.Present(() =>
            {
                Text = text;
                AddThemeColorOverride("font_color", turnSide == BoardSide.Opponent ? OpponentColor : PlayerColor);
                Visible = shown;
            });
        }));
    }
}
