using System;
using ArC.CardGames;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Shows which phase it is, for any game: it binds a GameSession (found by ArcDriver.BindAll) and shows each
/// PhaseStarted in step with the board (through the PresentationContext an ancestor provides), in the
/// colour of whoever is playing.
/// </summary>
[GlobalClass]
public partial class PhaseLabel : Label, IBindable<GameSession>
{
    /// <summary>The text's colour in each player's turn, to tell whose it is.</summary>
    [Export] public Color PlayerColor { get; set; } = Colors.White;
    [Export] public Color OpponentColor { get; set; } = Colors.White;

    readonly WhileInTree following = new();

    public void Bind(GameSession session)
    {
        var presentation = this.DependOn<PresentationContext>();
        following.Follow(this, session.EventBus.Subscribe<PhaseStartedEvent>(started =>
        {
            var text = PhaseNames.Of(started.Phase, session);
            var turnSide = session.SideOf(started.TurnPlayer);
            presentation.Present(() =>
            {
                Text = text;
                AddThemeColorOverride("font_color", turnSide == BoardSide.Opponent ? OpponentColor : PlayerColor);
            });
        }));
    }
}
