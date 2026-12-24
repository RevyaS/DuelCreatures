using System.Linq;
using ArC.CardGames.Rules;
using Godot;

/// <summary>Skills effects gave the card (e.g. "this unit gets '[AUTO] ...' until end of turn"); hidden when there are none.</summary>
[Tool]
public partial class GrantedSkillsPart : RichTextLabel, ICardDetailPart
{
    [Export] public string Title { get; set { field = value; RenderSample(); } } = "Granted:";
    [Export] public Color TextColor { get; set { field = value; RenderSample(); } } = new(0.55f, 0.85f, 1f);
    /// <summary>How high the icons in the text are (the game's ITextIcons), as a ratio of the font size.</summary>
    [Export] public float IconScale { get; set { field = value; RenderSample(); } } = 1.2f;

    /// <summary>Editor only: the skills shown there.</summary>
    [ExportGroup("Editor preview")]
    [Export(PropertyHint.MultilineText)] public string SampleText { get; set { field = value; RenderSample(); } } = "[AUTO] When this unit attacks, it gets power +5000.";

    public override void _Ready() => RenderSample();

    private void RenderSample()
    {
        if(EditorSample.Shows(this)) Write(SampleText);
    }

    public void Show(CardDetail detail)
    {
        Visible = !detail.IsFocused && detail.GrantedSkills.Count > 0;
        if(!Visible) return;

        var interpreter = this.DependOn<ISkillTextInterpreter>(SkillKindInterpreter.Instance);
        Write(string.Join("\n", detail.GrantedSkills.Select(interpreter.Describe)));
    }

    private void Write(string skills)
    {
        Clear();
        PushColor(TextColor);
        AddText(Title);
        Newline();
        CardTextWriter.WriteWords(this, skills, this.DependOn<ITextIcons>(NoTextIcons.Instance), Mathf.RoundToInt(GetThemeFontSize("normal_font_size") * IconScale));
        Pop();
    }
}
