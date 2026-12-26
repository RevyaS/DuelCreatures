using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Stats;

/// <summary>
/// Keeps every Character on the board showing its state in play (<see cref="CharacterState"/>): its power with effects and
/// the DON!! given to it. The Characters lie in one row, whose cards have no slot of their own to show stats on (the Leader
/// has one: OnePiecePresentation.FieldStats). Read after each move and each time the game settles, and given to the cards in
/// order with the board's animations.
/// </summary>
public sealed class CharacterStates : IDisposable
{
    readonly OnePieceGameSession session;
    readonly ArcDriver driver;
    readonly SettledReading reading;
    readonly IDisposable moves;

    public CharacterStates(OnePieceGameSession session, ArcDriver driver)
    {
        this.session = session;
        this.driver = driver;
        reading = SettledReading.Of(session.EventBus, driver.ContextFor(BoardSide.Both), ReadStates, Show);
        moves = session.EventBus.Subscribe<CardsMovedEvent>(_ => reading.Read());
    }

    private List<(IZoneView View, CardBase Card, CharacterState State)> ReadStates()
        => (from area in new[] { session.Game.Board.Player1Area, session.Game.Board.Player2Area }
            from character in area.CharacterArea.CardsInPlay
            select (driver.ViewOf(area.CharacterArea), character.Card, CharacterState.Of(character))).ToList();

    private static void Show(List<(IZoneView View, CardBase Card, CharacterState State)> states)
    {
        foreach(var (view, card, state) in states)
        {
            if(view.FindCardNode(card) is OnePieceCardComponent node) node.ShowInPlay(state);
        }
    }

    public void Dispose()
    {
        moves.Dispose();
        reading.Dispose();
    }
}
