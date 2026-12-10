using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// The commands the IActivationGate an ancestor provides offers for the card where it is (e.g. "Xyz Summon" on an Xyz
/// monster in the Extra Deck), on the Buttons placed under it in the details scene (styled there: font, size): the
/// first command on the first button, and so on, each reading its command's label; unused buttons hide. More commands
/// than buttons fails, naming the part: add a button. Refreshed whenever the gate changes, so only what can be done now
/// is offered. Hidden when there is none, when read-only (no gate) and when one effect is in focus. An HBox or a VBox,
/// as the scene lays the buttons out.
/// </summary>
[Tool]
public partial class CardCommandsPart : BoxContainer, ICardDetailPart
{
    CardDetail? detail;
    IActivationGate? gate;
    readonly Dictionary<Button, CardCommand> assigned = [];
    bool connected;

    IReadOnlyList<Button> Buttons => GetChildren().OfType<Button>().ToList();

    public void Show(CardDetail detail)
    {
        this.detail = detail;
        UseGate(detail.IsFocused ? null : ActivationGates.ProvidedTo(this));
        Refresh();
    }

    private void Refresh()
    {
        if(!connected)
        {
            foreach(var button in Buttons) button.Pressed += () => OnPressed(button);
            connected = true;
        }
        IReadOnlyList<CardCommand> commands = detail is not null && gate is not null ? gate.CommandsFor(detail.Card, detail.From) : [];
        var buttons = Buttons;
        if(commands.Count > buttons.Count)
        {
            throw new InvalidOperationException($"{GetPath()} has {buttons.Count} button(s) for {commands.Count} commands ({string.Join(", ", commands.Select(command => command.Label))}): add a Button under it in the details scene");
        }
        assigned.Clear();
        for(int i = 0; i < buttons.Count; i++)
        {
            var button = buttons[i];
            button.Visible = i < commands.Count;
            if(i >= commands.Count) continue;
            button.Text = commands[i].Label;
            assigned[button] = commands[i];
        }
        Visible = commands.Count > 0;
    }

    private void OnPressed(Button button)
    {
        if(detail is not null && gate is not null && assigned.TryGetValue(button, out var command)) gate.Invoke(detail.Card, detail.From, command);
    }

    private void UseGate(IActivationGate? next)
    {
        if(ReferenceEquals(gate, next)) return;
        if(gate is not null) gate.Changed -= Refresh;
        gate = next;
        if(gate is not null) gate.Changed += Refresh;
    }

    public override void _ExitTree()
    {
        if(gate is not null) gate.Changed -= Refresh;
        gate = null;
    }
}
