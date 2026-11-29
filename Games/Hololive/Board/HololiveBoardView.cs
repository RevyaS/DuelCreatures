using ArC.CardGames.Components;
using ArC.CardGames.Hololive;

public partial class HololiveBoardView : BoardView<HololiveGameSession, HololivePlayArea>
{
    protected override TwoPlayerBoard<HololivePlayArea> BoardOf(HololiveGameSession session) => session.Game.Board;
}
