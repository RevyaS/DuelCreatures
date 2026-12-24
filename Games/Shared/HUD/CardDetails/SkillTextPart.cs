using System.Linq;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// The card's own skills as text (the game's ISkillTextInterpreter, from the details root). Skills activated with a
/// button where the card is now (ISkillButtons, from the details root) are left to an ActivationListPart while an
/// activation gate is provided (in a game); read-only (no gate, e.g. the deck builder) or with
/// <see cref="IncludeActivatedSkills"/>, they're text here too.
/// </summary>
[Tool]
public partial class SkillTextPart : RichTextLabel, ICardDetailPart
{
    [Export] public string NoSkillsText { get; set { field = value; RenderSample(); } } = "This card has no skills";
    [Export] public bool IncludeActivatedSkills { get; set; }
    /// <summary>Whether attacks (AttackSkill, e.g. Hololive's arts) are listed here; off when a part of their own shows them.</summary>
    [Export] public bool IncludeAttacks { get; set; } = true;

    /// <summary>Editor only: the skills shown there; empty shows <see cref="NoSkillsText"/>.</summary>
    [ExportGroup("Editor preview")]
    [Export(PropertyHint.MultilineText)] public string SampleText { get; set { field = value; RenderSample(); } } = "[AUTO] When this card is placed, draw a card.\n[CONT] This card gets power +2000.";

    public override void _Ready() => RenderSample();

    private void RenderSample()
    {
        if(!EditorSample.Shows(this)) return;
        Clear();
        AddText(SampleText.Length > 0 ? SampleText : NoSkillsText);
    }

    public void Show(CardDetail detail)
    {
        var interpreter = this.DependOn<ISkillTextInterpreter>(SkillKindInterpreter.Instance);
        if(detail.FocusText is { } text)
        {
            // One part of a skill (e.g. a "Choose one of" option)
            Clear();
            AddText(text);
            Visible = true;
            return;
        }
        if(detail.Focus is { } focus)
        {
            // One effect, whatever its kind (e.g. the effect a card stands for in a list to pick from)
            Clear();
            AddText(interpreter.Describe(focus));
            Visible = true;
            return;
        }
        // Effects with a button (the ActivationListPart's) aren't repeated here; read-only, there are no buttons
        var readOnly = ActivationGates.ProvidedTo(this) is null;
        var buttons = this.DependOn<ISkillButtons>(SkillButtons.ManuallyActivated);
        // A skill the interpreter writes nothing for (e.g. no printed text) isn't listed
        var skills = detail.AllSkills.Except(detail.GrantedSkills)
            .Where(skill => IncludeAttacks || skill is not ArC.CardGames.Skills.AttackSkill)
            .Where(skill => IncludeActivatedSkills || readOnly || !buttons.HasButton(skill, detail))
            .Select(interpreter.Describe)
            .Where(text => text.Length > 0)
            .ToList();
        var hasOwnSkills = detail.AllSkills.Except(detail.GrantedSkills).Any();
        // Attacks shown by their own part still count as skills: no "no skills" text under them

        Clear();
        // AddText (not BBCode): skill text has brackets like [AUTO]
        AddText(skills.Count > 0
            ? string.Join("\n", skills)
            : hasOwnSkills ? string.Empty : NoSkillsText);
        // An empty NoSkillsText hides the part for a card without skills
        Visible = skills.Count > 0 || !hasOwnSkills && NoSkillsText.Length > 0;
    }
}
