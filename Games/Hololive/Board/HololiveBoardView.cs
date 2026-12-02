using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;

public partial class HololiveBoardView : BoardView<HololiveGameSession, HololivePlayArea>
{
    MemberStates? memberStates;

    protected override TwoPlayerBoard<HololivePlayArea> BoardOf(HololiveGameSession session) => session.Game.Board;

    // Cheer cards are face down only in the cheer deck and in life
    protected override IEnumerable<ICardSpace> SecondDeckZones(HololivePlayArea area) => [area.CheerDeck, area.Life];

    protected override void Configure(ArcDriver driver, HololiveGameSession session) => memberStates = new MemberStates(session, driver);

    public override void _ExitTree()
    {
        base._ExitTree();
        memberStates?.Dispose();
    }
}
