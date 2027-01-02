using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;

public partial class HololiveBoardView : BoardView<HololiveGameSession, HololivePlayArea>
{
    readonly HololivePresentation look = new();

    CheerAttachments? cheerAttachments;
    MemberStates? memberStates;

    protected override GamePresentation Presentation => look;

    protected override TwoPlayerBoard<HololivePlayArea> BoardOf(HololiveGameSession session) => session.Game.Board;

    // Cheer cards are face down only in the cheer deck and in life
    protected override IEnumerable<ICardSpace> SecondDeckZones(HololivePlayArea area) => [area.CheerDeck, area.Life];

    protected override void Configure(ArcDriver driver, HololiveGameSession session)
    {
        // The phase and turn labels, the battle lines
        driver.BindAll<ArC.CardGames.Rules.GameSession>(this, session);
        driver.BindAll(this, session);
    }

    protected override void OnStarted(ArcDriver driver, HololiveGameSession session)
    {
        // In this order: a cheer goes under its member, then the member counts it
        cheerAttachments = new CheerAttachments(session.EventBus, driver, look);
        memberStates = new MemberStates(session, driver);
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        cheerAttachments?.Dispose();
        memberStates?.Dispose();
    }
}
