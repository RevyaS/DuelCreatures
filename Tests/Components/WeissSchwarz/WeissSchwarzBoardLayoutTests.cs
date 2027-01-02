using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.WeissSchwarz;
using GdUnit4;
using Godot;

namespace ComponentTests.WeissSchwarz;

/// <summary>
/// Weiss Schwarz's board on a phone's screen: nothing covers another, the positions face the opponent's, and the piles'
/// counts are in the corner that shows.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class WeissSchwarzBoardLayoutTests : ComponentTestBase
{
    static readonly Rect2 Screen = new(0, 0, 1080, 2160);
    static readonly string[] Areas = [ "%Player1Area", "%Player2Area" ];

    private async Task<WeissSchwarzBoardView> Board()
    {
        Stage.Size = Screen.Size;
        var input = GD.Load<PackedScene>("res://Games/WeissSchwarz/Board/WeissSchwarzInputProvider.tscn").Instantiate<Control>();
        Stage.AddChild(input);
        input.Size = Screen.Size;
        await LaidOut();
        return input.Descendants<WeissSchwarzBoardView>().Single();
    }

    // Where a turned control is on the screen
    private static Rect2 OnScreen(Control control) => (control.GetGlobalTransform() * new Rect2(Vector2.Zero, control.Size)).Abs();

    [TestCase(Timeout = 60000)]
    [TestCategory("Shared")]
    public async Task NothingCoversAnother()
    {
        var board = await Board();
        board.Descendants<PhaseLabel>().Single().Text = "Attack Phase";
        board.Descendants<TurnNumberLabel>().Single().Text = "Turn 20";
        board.Descendants<BoardButtonView>().Single().Visible = true;
        await LaidOut();

        var nextPhase = OnScreen(board.Descendants<BoardButtonView>().Single());
        Check(nextPhase.End.X <= Screen.End.X - 16, $"Next Phase {nextPhase} touches the screen's edge");
        string[] zones = [ "Stock", "Climax", "Level", "CenterLeft", "CenterMiddle", "CenterRight", "BackLeft", "BackRight", "Clock", "Memory", "Deck", "WaitingRoom" ];
        var parts = Areas.SelectMany(area => zones.Select(zone => board.GetNode(area).GetNode<Control>($"%{zone}")))
            .Concat([ board.GetNode<Control>("%OppHand"), board.GetNode<Control>("%PlayerHand"), board.Descendants<PhaseLabel>().Single(),
                board.Descendants<TurnNumberLabel>().Single(), board.Descendants<BoardButtonView>().Single() ]).ToList();
        foreach(var one in parts)
        {
            if(one.Name != "Stock") Check(Screen.Grow(1).Encloses(OnScreen(one)), $"{one.GetPath()} {OnScreen(one)} is off the screen");
            foreach(var other in parts.Where(other => other != one))
                Check(!OnScreen(one).Grow(-1).Intersects(OnScreen(other)), $"{one.GetPath()} {OnScreen(one)} covers {other.GetPath()} {OnScreen(other)}");
        }
    }

    // An attack goes straight across
    [TestCase(Timeout = 60000)]
    public async Task ThePositionsFaceTheOpponents()
    {
        var board = await Board();
        foreach(var (own, across) in new[] { ("%CenterLeft", "%CenterRight"), ("%CenterMiddle", "%CenterMiddle"), ("%CenterRight", "%CenterLeft") })
            Near(OnScreen(board.GetNode("%Player1Area").GetNode<Control>(own)).GetCenter().X,
                OnScreen(board.GetNode("%Player2Area").GetNode<Control>(across)).GetCenter().X, $"{own} across from {across}", within: 2);
    }

    [TestCase(Timeout = 60000)]
    public async Task TheCountsAreInTheTopRightCorners()
    {
        var board = await Board();
        var area = board.GetNode("%Player1Area");
        foreach(var name in new[] { "%Stock", "%Deck", "%WaitingRoom" })
        {
            var pile = area.GetNode<Control>(name);
            var count = pile.Descendants<Label>().Single(label => label.Name == "CardCount");
            count.Text = "50";
            await LaidOut();
            var (place, shown) = (OnScreen(pile), OnScreen(count));
            Check(Screen.Encloses(shown), $"{name}'s count {shown} is off the screen");
            Near(place.End.X, shown.End.X, $"{name}'s count at its right edge", within: 3);
            Near(0, count.GetGlobalTransform().Rotation, $"how {name}'s count is turned", within: 0.01f);
            Check(shown.GetCenter().Y < place.GetCenter().Y, $"{name}'s count {shown} isn't in the upper half of {place}");
        }

        var climaxes = OnScreen(area.Descendants<ClimaxCount>().Single());
        var waitingRoom = area.GetNode<StackZone>("%WaitingRoom");
        Check(OnScreen(waitingRoom.GetNode<Control>("%CardCount")).Position.Y >= climaxes.End.Y - 10, "the waiting room's count is beside the climaxes, not under them");
        Near(OnScreen(waitingRoom).GetCenter().X, climaxes.GetCenter().X, "the climaxes' middle", within: 2);
    }

    [TestCase(Timeout = 60000)]
    public async Task TheClimaxesInTheWaitingRoomAreCounted()
    {
        var board = await Board();
        var pile = board.GetNode("%Player1Area").GetNode<StackZone>("%WaitingRoom");
        var count = pile.Descendants<ClimaxCount>().Single();
        var climax = new WeissSchwarzClimaxCard("A climax", default!, default);
        var cards = NewCards(2).Append(climax).Select(card => new CardSnapshot(card, ArC.CardGames.Components.Facing.UP)).ToList();
        pile.Apply(new ZoneCardsArrived([ climax ], null, new CardMove("test"), new(cards, null)), null);
        Same("CX 1", count.Text, "climaxes after one arrived");
        pile.Apply(new ZoneCardsLeft([ climax ], null, new(cards.Take(2).ToList(), null)), null);
        Same("CX 0", count.Text, "climaxes after it left");
    }
}
