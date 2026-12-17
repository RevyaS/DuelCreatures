using System;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// How a card flies for one move when it isn't straight from A to B (e.g. a card shown while it's activated on the way, or
/// an Xyz monster waiting above its zone for its materials): it moves <see cref="CardFlight.Copy"/> as it likes and ends on
/// <see cref="CardFlight.To"/>. A game gives one per move (<see cref="Presenter.UsePath"/>).
/// </summary>
public delegate Task CardPath(CardFlight flight);

/// <summary>
/// One card's flight along a <see cref="CardPath"/>: <see cref="Copy"/> (in <see cref="Layer"/>, freed once the path ends) shows
/// <see cref="Card"/> from <see cref="From"/> to <see cref="To"/> (re-read every frame, it may still move), in the move's
/// <see cref="Timing"/>. <see cref="StartsFaceUp"/>: whether it was seen face up where it left (not from a hidden hand or pile);
/// the copy shows the face it lands with.
/// </summary>
public sealed record CardFlight(CardBase Card, Card Copy, Transform2D From, Func<Transform2D> To, Transition Timing,
    bool StartsFaceUp, PresentationContext Context, CardFlightLayer Layer);
