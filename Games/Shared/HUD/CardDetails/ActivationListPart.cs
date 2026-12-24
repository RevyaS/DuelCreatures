using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// One button per skill activated from the details where the card is now (ISkillButtons, from the details root), own
/// and granted. A button is enabled only while the IActivationGate an ancestor provides allows it, and is re-checked whenever the gate changes, so it can't be
/// pressed when the game isn't asking. With no gate provided (read-only, e.g. the deck builder) it shows nothing.
/// </summary>
[Tool]
public partial class ActivationListPart : VBoxContainer, ICardDetailPart
{
    [Export] public int FontSize { get; set { field = value; RenderSample(); } } = 32;

    /// <summary>Editor only: the button shown there, once usable and once not.</summary>
    [ExportGroup("Editor preview")]
    [Export] public string SampleText { get; set { field = value; RenderSample(); } } = "[ACT] Counter Blast 1: draw a card.";

    public override void _Ready() => RenderSample();

    private void RenderSample()
    {
        if(!EditorSample.Shows(this)) return;
        EditorSample.Clear(this);
        AddChild(NewButton(SampleText));
        var unusable = NewButton(SampleText);
        unusable.Disabled = true;
        AddChild(unusable);
    }

    private Button NewButton(string text)
    {
        var button = new Button { Text = text, ClipText = true, AutowrapMode = TextServer.AutowrapMode.WordSmart, Alignment = HorizontalAlignment.Left };
        button.AddThemeFontSizeOverride("font_size", FontSize);
        return button;
    }

    readonly List<(Button Button, ISkill Skill)> buttons = [];
    readonly DetailActivations activations = new();

    public void Show(CardDetail detail)
    {
        this.FreeChildren();
        buttons.Clear();

        // Read-only (no gate provided, e.g. the deck builder) or one effect in focus: no buttons, the skill text shows it
        activations.Follow(this, detail, Refresh);
        if(!activations.Available)
        {
            Visible = false;
            return;
        }
        var interpreter = this.DependOn<ISkillTextInterpreter>(SkillKindInterpreter.Instance);
        var withButtons = this.DependOn<ISkillButtons>(SkillButtons.ManuallyActivated);
        foreach(var skill in detail.AllSkills.Where(skill => withButtons.HasButton(skill, detail)))
        {
            // A skill the interpreter writes nothing for still needs its button: it reads its name
            var button = NewButton(interpreter.Describe(skill) is { Length: > 0 } text ? text : SkillKindInterpreter.Instance.Describe(skill));
            button.Pressed += () => activations.Activate(skill);
            AddChild(button);
            buttons.Add((button, skill));
        }
        Visible = buttons.Count > 0;
        Refresh();
    }

    // Enabled exactly while the gate allows it
    private void Refresh()
    {
        foreach(var (button, skill) in buttons) button.Disabled = !activations.CanActivate(skill);
    }
}
