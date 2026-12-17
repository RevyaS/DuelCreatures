using ArC.CardGames.Components;
using ArC.CardGames.YuGiOh;

// The YuGiOh board (see BoardView): %Player1Area and %Player2Area hold one zone node per YuGiOhPlayArea zone,
// %ExtraMonsterZone1/2 are shared. The life points in each play area scene are bound to their play area by the driver.
// Activations and Xyz Summons are played by YuGiOhActivations, as YuGiOhPresentation says.
public partial class YuGiOhBoardView : BoardView<YuGiOhGameSession, YuGiOhPlayArea>
{
    readonly YuGiOhPresentation look = new();
    YuGiOhActivations? activations;

    protected override GamePresentation Presentation => look;

    protected override TwoPlayerBoard<YuGiOhPlayArea> BoardOf(YuGiOhGameSession session) => session.Game.Board;

    protected override void Configure(ArcDriver driver, YuGiOhGameSession session)
    {
        activations = new YuGiOhActivations(session, driver, look);
    }

    public override void _ExitTree()
    {
        activations?.Dispose();
        base._ExitTree();
    }
}
