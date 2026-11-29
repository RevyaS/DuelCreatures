using ArC.CardGames.Components;
using ArC.CardGames.Hololive;

// The Hololive board (see BoardView): %Player1Area and %Player2Area hold one zone node per HololivePlayArea zone.
public partial class HololiveBoard : BoardView<HololiveGameSession, HololivePlayArea>
{
    protected override TwoPlayerBoard<HololivePlayArea> BoardOf(HololiveGameSession session) => session.Game.Board;
}
