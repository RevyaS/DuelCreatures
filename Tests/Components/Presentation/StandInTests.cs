using System;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using GdUnit4;
using Godot;
using static ComponentTestBase;

namespace ComponentTests.Presentation;

/// <summary>A card is hidden while its copy stands in for it, and always comes back.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class StandInTests : ComponentTestBase
{
    private (CardFlightLayer Flights, CardBase Card, Card Node) SetUp()
    {
        var flights = new CardFlightLayer();
        Stage.AddChild(flights);
        var card = NewCards(1)[0];
        var node = CardScenes.Create(card);
        Stage.AddChild(node);
        return (flights, card, node);
    }

    [TestCase]
    public async Task HidesTheCardWhileUp()
    {
        var (flights, card, node) = SetUp();
        var standIn = new StandIn(flights, card, Transform2D.Identity, true, null, node, null);
        Same(0f, node.Modulate.A, "the card's opacity while its copy is up");
        Same(1, flights.GetChildCount(), "copies up");

        standIn.Dispose();
        await LaidOut();
        Same(1f, node.Modulate.A, "the card's opacity once its copy is gone");
        Same(0, flights.GetChildCount(), "copies left");
    }

    [TestCase]
    public async Task FailedFlightGivesTheCardBack()
    {
        var (flights, card, node) = SetUp();
        var failed = false;
        try
        {
            await flights.Fly(card, Transform2D.Identity, () => Transform2D.Identity, new Transition(0.1f), true, null, [node],
                _ => throw new InvalidOperationException("a broken animation"));
        }
        catch(InvalidOperationException)
        {
            failed = true;
        }
        await LaidOut();
        Check(failed, "the failure is passed on, to be reported");
        Same(1f, node.Modulate.A, "the card's opacity after the failed flight");
        Same(0, flights.GetChildCount(), "copies left");
    }
}
