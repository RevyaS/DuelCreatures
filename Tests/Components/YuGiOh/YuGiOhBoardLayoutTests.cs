using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using GdUnit4;
using Godot;

namespace ComponentTests.YuGiOh;

/// <summary>
/// YuGiOh's board on a phone's screen: the tilted piles go past its edges, but pressing what shows of one presses it,
/// as does its button in the status bar; the phase buttons, the Extra Monster Zones and the phase don't cover each other.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class YuGiOhBoardLayoutTests : ComponentTestBase
{
    static readonly Rect2 Screen = new(0, 0, 1080, 2160);
    static readonly string[] Phases = [ "Draw Phase", "Standby Phase", "Main Phase 1", "Battle Phase", "Main Phase 2", "End Phase" ];

    private async Task<Control> Board()
    {
        Stage.Size = Screen.Size;
        var input = GD.Load<PackedScene>("res://Games/YuGiOh/Board/YuGiOhInputProvider.tscn").Instantiate<Control>();
        Stage.AddChild(input);
        input.Size = Screen.Size;
        await LaidOut();
        return input.GetNode<Control>("%YuGiOhBoardView");
    }

    // Where a turned control is on the screen
    private static Rect2 OnScreen(Control control) => control.GetGlobalTransform() * new Rect2(Vector2.Zero, control.Size);

    [TestCase(Timeout = 60000)]
    public async Task WhatShowsOfAPilePressesIt()
    {
        var board = await Board();
        var piles = board.Descendants<StackZone>().ToList();
        Same(8, piles.Count, "four piles for each player");
        List<IZoneView> pressed = [];
        foreach(var pile in piles) pile.Clicked += (zone, _) => pressed.Add(zone);
        foreach(var pile in piles)
        {
            // Its corner on the screen, a little inside it
            var place = pile.GetParent<Control>();
            var inward = pile.GlobalPosition.X < Screen.Size.X / 2 ? OnScreen(place).End.X - 30 : OnScreen(place).Position.X + 30;
            var at = new Vector2(inward, OnScreen(place).GetCenter().Y);
            Check(Screen.HasPoint(at), $"{pile.GetPath()} has no corner on the screen");
            pressed.Clear();
            await Tap(at);
            Check(pressed.Count == 1 && ReferenceEquals(pressed[0], pile), $"a press on the corner of {pile.GetPath()} pressed [{string.Join(", ", pressed.Select(zone => ((Node)zone).GetPath()))}]");
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task TheBarCountsThePiles_AndItsButtonsPressThem()
    {
        Engine.TimeScale = 8;
        try
        {
            Stage.Size = Screen.Size;
            var game = GD.Load<PackedScene>("res://DebugBoardRunner/YuGiOhBotSession.tscn").Instantiate<Control>();
            Stage.AddChild(game);
            var provider = game.GetNode<YuGiOhInputProvider>("%InputProviderComponent");
            var bar = provider.GetNode<YuGiOhStatusBar>("%PlayerStatus");
            var area = provider.GetNode("%YuGiOhBoardView").GetNode("%Player1Area");
            foreach(var (button, pile) in new[] { ("ExtraDeck", "ExtraMonsterDeck"), ("Graveyard", "Graveyard"), ("Banished", "BanishZone") })
            {
                var view = area.GetNode<StackZone>($"%{pile}");
                var pressed = 0;
                view.Clicked += (_, _) => pressed++;
                bar.GetNode<Button>($"%{button}").EmitSignal(BaseButton.SignalName.Pressed);
                Same(1, pressed, $"presses of {pile} by the bar's {button}");
            }

            // The graveyard fills as the bots play, and the bar follows it
            var graveyard = area.GetNode<StackZone>("%Graveyard");
            for(int i = 0; i < 3000 && graveyard.CountValue == 0; i++) await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
            Check(graveyard.CountValue > 0, "nothing reached the graveyard");
            for(int i = 0; i < 600 && Text() != $"GRAVE {graveyard.CountValue}"; i++) await Stage.ToSignal(Stage.GetTree(), SceneTree.SignalName.ProcessFrame);
            Same($"GRAVE {graveyard.CountValue}", Text(), "the bar's graveyard");

            string Text() => bar.GetNode<Button>("%Graveyard").Text;
        }
        finally
        {
            Engine.TimeScale = 1;
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task TheBarsStayClearOfTheHands()
    {
        var board = await Board();
        var input = board.GetNode("../..");
        foreach(var (bar, hand) in new[] { ("%PlayerStatus", "%PlayerHand"), ("%OpponentStatus", "%OppHand") })
        {
            // With the most each part has to hold
            var view = input.GetNode(bar);
            view.GetNode<CountingLabel>("%Deck").Value = 60;
            view.GetNode<CountingLabel>("%LifePoints").Value = 16000;
            view.GetNode<Button>("%ExtraDeck").Text = "EXTRA 15";
            view.GetNode<Button>("%Graveyard").Text = "GRAVE 60";
            view.GetNode<Button>("%Banished").Text = "BANISH 60";
            await LaidOut();
            var parts = OnScreen(view.GetNode<Control>("%Parts"));
            Check(Screen.Encloses(parts), $"{bar} {parts} is off the screen");
            Check(!parts.Intersects(OnScreen(board.GetNode<Control>(hand))), $"{bar} {parts} covers {hand} {OnScreen(board.GetNode<Control>(hand))}");
        }
    }

    [TestCase(Timeout = 60000)]
    [TestCategory("Shared")]
    public async Task NothingInTheMiddleRowCoversAnother()
    {
        var board = await Board();
        var phase = board.Descendants<PhaseLabel>().Single();
        var height = board.GetNode<Control>("%ExtraMonsterZone1").GetParent<Control>().Size.Y;
        foreach(var name in Phases)
        {
            phase.Text = name;
            await LaidOut();
            Same(height, board.GetNode<Control>("%ExtraMonsterZone1").GetParent<Control>().Size.Y, $"the row's height during {name}");
            var row = board.Descendants<BoardButtonView>().Cast<Control>()
                .Append(phase).Append(board.Descendants<TurnNumberLabel>().Single())
                .Append(board.GetNode<Control>("%ExtraMonsterZone1")).Append(board.GetNode<Control>("%ExtraMonsterZone2")).ToList();
            Same(6, row.Count, "two buttons, two labels and two zones");
            foreach(var one in row)
            {
                Check(Screen.Encloses(OnScreen(one)), $"{one.Name} {OnScreen(one)} is off the screen");
                foreach(var other in row.Where(other => other != one))
                    Check(!OnScreen(one).Intersects(OnScreen(other)), $"during {name}, {one.Name} {OnScreen(one)} covers {other.Name} {OnScreen(other)}");
            }
        }
    }

    [TestCase(Timeout = 60000)]
    public async Task TheTiltedPilesStandApart_AndThePhaseButtonsOffTheEdges()
    {
        var board = await Board();
        foreach(var area in new[] { "%Player1Area", "%Player2Area" })
        {
            var piles = new[] { "%BanishZone", "%Graveyard", "%Deck" }.Select(name => board.GetNode(area).GetNode<Control>(name)).ToList();
            Apart(piles[0], piles[1], 6);
            Apart(piles[1], piles[2], 6);
        }
        foreach(var button in board.Descendants<BoardButtonView>())
            Check(Screen.Grow(-16).Encloses(new Rect2(new(OnScreen(button).Position.X, 100), OnScreen(button).Size)), $"{button.Name} {OnScreen(button)} touches the screen's edge");
    }

    [TestCase(Timeout = 60000)]
    public async Task EverythingAboveAChainsPromptTakesTheCard()
    {
        Stage.Size = Screen.Size;
        var picker = GD.Load<PackedScene>("res://Games/YuGiOh/HUD/Prompts/YuGiOhSwipeUpPicker.tscn").Instantiate<YuGiOhSwipeUpPicker>();
        Stage.AddChild(picker);
        picker.Show();
        await LaidOut();
        var area = OnScreen(picker.GetNode<Control>("%PickArea"));
        var prompt = OnScreen(picker.GetNode<Control>("%Prompt").GetParent<Control>());
        Same(Vector2.Zero, area.Position, "where the drop area starts");
        Near(Screen.Size.X, area.Size.X, "the drop area's width");
        Near(prompt.Position.Y, area.End.Y, "where the drop area ends");
        Near(Screen.Size.X, prompt.Size.X, "the prompt's width");
    }

    // However many of them show at once
    [TestCase(Timeout = 60000)]
    public async Task TheDetailsButtonsAreUnderThem_OffTheSkills()
    {
        var details = await Put<YuGiOhCardDetails>("res://Games/YuGiOh/HUD/CardDetails/YuGiOhCardDetails.tscn", 900, _ => {});
        var actions = details.GetNode<Control>("Outside/Actions");
        foreach(var action in actions.GetChildren().OfType<Control>())
        {
            action.Show();
            await LaidOut();
            Check(actions.GetGlobalRect().Position.Y >= details.GetGlobalRect().End.Y,
                $"with {action.Name}, the buttons {actions.GetGlobalRect()} cover the details {details.GetGlobalRect()}");
        }
    }
}
