using ArC.CardGames.Components;
using ArC.CardGames.WeissSchwarz;

public partial class WeissSchwarzBoardView : BoardView<WeissSchwarzGameSession, WeissSchwarzPlayArea>
{
    // Weiss Schwarz's moves, sounds, volumes and holds
    protected override GamePresentation Presentation { get; } = new WeissSchwarzPresentation();

    protected override TwoPlayerBoard<WeissSchwarzPlayArea> BoardOf(WeissSchwarzGameSession session) => session.Game.Board;

    protected override void Configure(ArcDriver driver, WeissSchwarzGameSession session)
    {
        // The phase labels
        driver.BindAll<ArC.CardGames.Rules.GameSession>(this, session);
        driver.BindAll(this, session);
    }
}
