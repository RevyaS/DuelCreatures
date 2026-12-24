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
    CardDetail? detail;
    IActivationGate? gate;

    public void Show(CardDetail detail)
    {
        this.detail = detail;
        this.FreeChildren();
        buttons.Clear();

        // Read-only (no gate provided, e.g. the deck builder) or one effect in focus: no buttons, the skill text shows it
        if(detail.IsFocused || ActivationGates.ProvidedTo(this) is not { } provided)
        {
            UseGate(null);
            Visible = false;
            return;
        }
        UseGate(provided);
        var interpreter = this.DependOn<ISkillTextInterpreter>(SkillKindInterpreter.Instance);
        var withButtons = this.DependOn<ISkillButtons>(SkillButtons.ManuallyActivated);
        foreach(var skill in detail.AllSkills.Where(skill => withButtons.HasButton(skill, detail)))
        {
            // A skill the interpreter writes nothing for still needs its button: it reads its name
            var button = NewButton(interpreter.Describe(skill) is { Length: > 0 } text ? text : SkillKindInterpreter.Instance.Describe(skill));
            button.Pressed += () => OnPressed(skill);
            AddChild(button);
            buttons.Add((button, skill));
        }
        Visible = buttons.Count > 0;
        Refresh();
    }

    private void OnPressed(ISkill skill)
    {
        if(detail is null || gate is null || !gate.CanActivate(detail.Card, detail.From, skill)) return;
        gate.Activate(detail.Card, detail.From, skill);
    }

    // Enabled exactly while the gate allows it
    private void Refresh()
    {
        foreach(var (button, skill) in buttons)
        {
            button.Disabled = detail is null || gate is null || !gate.CanActivate(detail.Card, detail.From, skill);
        }
    }

    private void UseGate(IActivationGate? next)
    {
        if(gate.IsSame(next)) return;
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
