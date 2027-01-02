using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using GdUnit4;
using Godot;

namespace ComponentTests.Board;

/// <summary>What's drawn over the zones doesn't take their presses, and what does take them is reported.</summary>
[TestSuite]
[RequireGodotRuntime]
public sealed class BoardMouseTests : ComponentTestBase
{
    static readonly Rect2 Place = new(40, 40, 400, 300);

    private async Task<CardSlot> Slot()
    {
        var zone = new TestSlot();
        return await Put<CardSlot>("res://Games/Shared/Board/Zones/CardSlot.tscn", 0, view => view.Ready += () => view.Bind(zone));
    }

    // Draws control over whatever is on the stage
    private async Task<T> Cover<T>(T control) where T : Control
    {
        Stage.AddChild(control);
        control.Position = Place.Position;
        control.Size = Place.Size;
        await LaidOut();
        return control;
    }

    private static List<CardBase?> ClicksOn(IZoneView zone)
    {
        List<CardBase?> clicks = [];
        zone.Clicked += (_, card) => clicks.Add(card);
        return clicks;
    }

    // A spacer, a background or a container over a zone blocks it until the board lets presses through
    [TestCase]
    public async Task PressesGoThroughDecorations()
    {
        foreach(Func<Control> decoration in new Func<Control>[] { () => new Control(), () => new ColorRect(), () => new PanelContainer(), () => new MarginContainer() })
        {
            var slot = await Slot();
            var cover = await Cover(decoration());
            var clicks = ClicksOn(slot);
            await Tap(slot.GetGlobalRect().GetCenter());
            Same(0, clicks.Count, $"clicks under a {cover.GetClass()} before");
            BoardMouse.LetThrough(Stage);
            await Tap(slot.GetGlobalRect().GetCenter());
            Same(1, clicks.Count, $"clicks under a {cover.GetClass()} after");
            slot.Free();
            cover.Free();
        }
    }

    // Decorations nested in decorations, too
    [TestCase]
    public async Task ReachesNestedDecorations()
    {
        var outer = await Cover(new MarginContainer());
        var inner = new ColorRect();
        outer.AddChild(inner);
        BoardMouse.LetThrough(Stage);
        Same(Control.MouseFilterEnum.Ignore, inner.MouseFilter, "the inner one");
    }

    // A button in a layout still works
    [TestCase]
    public async Task KeepsButtons()
    {
        var layout = await Cover(new MarginContainer());
        var button = new Button();
        layout.AddChild(button);
        await LaidOut();
        var presses = 0;
        button.Pressed += () => presses++;
        BoardMouse.LetThrough(Stage);
        await Tap(button.GetGlobalRect().GetCenter());
        Same(1, presses, "presses");
    }

    // A control something listens to keeps its presses
    [TestCase]
    public async Task KeepsWhatTakesInput()
    {
        var gestures = await Cover(new Control());
        gestures.AddChild(new GestureDetector());
        var press = await Cover(new PressArea());
        BoardMouse.LetThrough(Stage);
        Check(gestures.MouseFilter == Control.MouseFilterEnum.Stop, "a control with a GestureDetector ignores the mouse");
        Check(press.MouseFilter == Control.MouseFilterEnum.Stop, "a control with its own _GuiInput ignores the mouse");
    }

    // A pile is pressed through what its scene draws over it
    [TestCase]
    public async Task PilesIgnoreTheirDecorations()
    {
        var pile = await Put<StackZone>("res://Games/Shared/Board/Zones/StackZone.tscn", 0, view =>
        {
            view.AddChild(new ColorRect());
            view.Ready += () => view.Bind(new TestZone());
        });
        var clicks = ClicksOn(pile);
        await Tap(pile.GetGlobalRect().GetCenter());
        Same(1, clicks.Count, "clicks");
    }

    // A button over a zone's middle is reported, with both names
    [TestCase]
    public async Task ReportsCoveredZones()
    {
        var slot = await Slot();
        var button = await Cover(new Button());
        var covered = BoardMouse.Covered(BoardMouse.Pressable(Stage));
        Check(covered.Count == 1 && covered[0].Zone == slot && covered[0].By == button, $"{covered.Count} reported");
        var text = covered[0].Describe();
        Check(text.Contains(slot.Name) && text.Contains(button.Name), text);
    }

    // Beneath the zone, beside its middle, hidden, or ignoring the mouse: nothing to report
    [TestCase]
    public async Task ReportsNothingElse()
    {
        await Cover(new Button());
        var slot = await Slot();
        var beside = await Cover(new Button());
        beside.Position = slot.GetGlobalRect().End + new Vector2(5, 5);
        var hidden = await Cover(new Button());
        hidden.Visible = false;
        var ignoring = await Cover(new ColorRect());
        ignoring.MouseFilter = Control.MouseFilterEnum.Ignore;
        Same(0, BoardMouse.Covered(BoardMouse.Pressable(Stage)).Count, "reported");
    }
}
