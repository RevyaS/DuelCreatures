using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// The commands that can be used on the card now (e.g. "Xyz Summon"), from the IActivationGate an ancestor provides, on
/// the Buttons placed under it in the scene, in order; unused buttons hide. More commands than buttons fails: add a
/// button. Hidden when there is none, when read-only (no gate) and when one effect is in focus.
/// </summary>
[Tool]
public partial class CardCommandsPart : BoxContainer, ICardDetailPart
{
    readonly DetailActivations activations = new();
    readonly Dictionary<Button, CardCommand> assigned = [];
    bool connected;

    IReadOnlyList<Button> Buttons => GetChildren().OfType<Button>().ToList();

    public void Show(CardDetail detail)
    {
        activations.Follow(this, detail, Refresh);
        Refresh();
    }

    private void Refresh()
    {
        if(!connected)
        {
            foreach(var button in Buttons) button.Pressed += () => OnPressed(button);
            connected = true;
        }
        var commands = activations.Commands;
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
        if(assigned.TryGetValue(button, out var command)) activations.Invoke(command);
    }
}
