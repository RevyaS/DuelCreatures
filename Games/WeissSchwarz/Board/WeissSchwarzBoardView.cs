using ArC.CardGames.Components;
using ArC.CardGames.WeissSchwarz;

public partial class WeissSchwarzBoardView : BoardView<WeissSchwarzGameSession, WeissSchwarzPlayArea>
{
    protected override TwoPlayerBoard<WeissSchwarzPlayArea> BoardOf(WeissSchwarzGameSession session) => session.Game.Board;

    // The damage being resolved has no place on the board yet: its cards pass from the deck to the clock or the waiting room
    protected override ICardSpace[] HiddenZones(WeissSchwarzPlayArea area) => [area.DamageResolution];

    protected override void Configure(ArcDriver driver, WeissSchwarzGameSession session)
    {
        // The phase labels
        driver.BindAll<ArC.CardGames.Rules.GameSession>(this, session);
        driver.BindAll(this, session);
    }
}
