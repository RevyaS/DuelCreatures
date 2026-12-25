using System;
using ArC.CardGames;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using Godot;

/// <summary>
/// Shows which turn of the game it is, both players' turns counted, for any game: it binds a GameSession (found by
/// ArcDriver.BindAll) and changes as each turn starts, in step with the board (through the PresentationContext an
/// ancestor provides). Empty until the first turn. Which phase it is: <see cref="PhaseLabel"/> or <see cref="PhaseBanner"/>.
/// </summary>
[GlobalClass]
public partial class TurnNumberLabel : Label, IBindable<GameSession>
{
    /// <summary>What it says; {0} is the turn's number.</summary>
    [Export] public string Format { get; set; } = "Turn {0}";

    readonly WhileInTree following = new();

    // The scene's text is only there to design with
    public override void _Ready() => Text = string.Empty;

    public void Bind(GameSession session)
    {
        var presentation = this.DependOn<PresentationContext>();

        following.Follow(this, session.EventBus.Subscribe<TurnStartedEvent>(started =>
        {
            presentation.Present(() => Text = string.Format(Format, started.Turn));
        }));
    }
}
