using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;

public partial class OnePieceBoardView : BoardView<OnePieceGameSession, OnePiecePlayArea>
{
    CharacterStates? characterStates;

    protected override GamePresentation Presentation { get; } = new OnePiecePresentation();

    protected override TwoPlayerBoard<OnePiecePlayArea> BoardOf(OnePieceGameSession session) => session.Game.Board;

    // DON!! cards are face down only in their deck; in play they fly from it
    protected override IEnumerable<ICardSpace> SecondDeckZones(OnePiecePlayArea area) => [ area.DonDeck, area.DonArea ];

    protected override void Configure(ArcDriver driver, OnePieceGameSession session)
    {
        // The phase and turn labels, the battle lines
        driver.BindAll<ArC.CardGames.Rules.GameSession>(this, session);
        driver.BindAll(this, session);
        characterStates = new CharacterStates(session, driver);
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        characterStates?.Dispose();
    }
}
