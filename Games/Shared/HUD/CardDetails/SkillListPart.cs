using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Rules;
using ArC.CardGames.Skills;
using Godot;

/// <summary>
/// The card's skills, one row each (%Rows); tapping a keyword opens %KeywordPopup. With an IActivationGate provided (in a
/// game), tapping a row that can be used now picks it (again drops it), and %Activate uses it: a button of the details
/// scene, outside the scroll so it stays in place. Without a gate (the deck builder) the rows only read. Skills granted
/// by effects are the GrantedSkillsPart's, unless they're activated from here.
/// </summary>
[Tool]
public partial class SkillListPart : VBoxContainer, ICardDetailPart
{
    [Export] public string NoSkillsText { get; set; } = "This card has no skills";
    /// <summary>Whether attacks (AttackSkill, e.g. Hololive's arts) are listed here; off when a part of their own shows them.</summary>
    [Export] public bool IncludeAttacks { get; set; } = true;
    [Export] public int FontSize { get; set { field = value; RenderSample(); } } = 32;
    [Export] public Color KeywordColor { get; set { field = value; RenderSample(); } } = new(1f, 0.85f, 0.2f);
    /// <summary>How high the icons in the text are (the game's ITextIcons), as a ratio of the font size.</summary>
    [Export] public float IconScale { get; set { field = value; RenderSample(); } } = 1.2f;
    /// <summary>A row's background: a skill that can be picked, the picked one (darker), and one only to read.</summary>
    [Export] public Color PickableColor { get; set { field = value; RenderSample(); } } = new(1f, 1f, 1f, 0.08f);
    [Export] public Color PickedColor { get; set { field = value; RenderSample(); } } = new(0f, 0f, 0f, 0.55f);
    [Export] public Color TextRowColor { get; set { field = value; RenderSample(); } } = new(0f, 0f, 0f, 0f);
    [Export] public int RowPadding { get; set { field = value; RenderSample(); } } = 6;

    /// <summary>Editor only: the text of each row there (one to read, one to pick, one picked), after a keyword.</summary>
    [ExportGroup("Editor preview")]
    [Export(PropertyHint.MultilineText)] public string SampleText { get; set { field = value; RenderSample(); } } = ": when this unit attacks, it gets power +5000.";

    private void RenderSample()
    {
        if(!EditorSample.Shows(this)) return;
        rows = GetNode<VBoxContainer>("%Rows");
        EditorSample.Clear(rows);
        shown.Clear();
        foreach(var color in new[] { TextRowColor, PickableColor, PickedColor })
        {
            var text = new CardText(0, 1);
            text.AppendFormatted(new Keyword("Keyword", "What it means"));
            text.AppendLiteral(SampleText);
            AddRow(null, text, pickable: false);
            shown[^1].Style.BgColor = color;
        }
    }

    VBoxContainer rows = null!;
    Button activate = null!;
    KeywordPopup popup = null!;
    readonly List<Row> shown = [];
    CardDetail? detail;
    IActivationGate? gate;
    Row? picked;
    string? activateText;

    sealed record Row(ISkill Skill, PanelContainer Panel, StyleBoxFlat Style, bool Pickable, List<Keyword> Keywords, string? ButtonLabel)
    {
        public bool OverKeyword { get; set; }
    }

    public override void _Ready()
    {
        // In the editor the part may be open on its own, with no details scene holding the button
        RenderSample();
        if(Engine.IsEditorHint()) return;
        FindNodes();
        activate.Pressed += OnActivate;
    }

    // Looked up again on every show: a C# rebuild resets fields in the editor
    private void FindNodes()
    {
        rows = GetNode<VBoxContainer>("%Rows");
        // The details scene's button (the part's own Owner holds it), outside the scrolled skills
        activate = Owner?.GetNodeOrNull<Button>("%Activate")
            ?? throw new System.InvalidOperationException($"{GetPath()}: the card details scene needs an %Activate button (outside the skills' scroll)");
        // The button's own text, as the scene sets it; a detail action's row puts its own label in while picked
        activateText ??= activate.Text;
        popup = GetNode<KeywordPopup>("%KeywordPopup");
    }

    public void Show(CardDetail detail)
    {
        FindNodes();
        this.detail = detail;
        rows.FreeChildren();
        shown.Clear();
        picked = null;
        popup.Hide();

        var interpreter = this.DependOn<ISkillTextInterpreter>(SkillKindInterpreter.Instance);
        var provided = ActivationGates.ProvidedTo(this);
        UseGate(detail.IsFocused ? null : provided);

        if(detail.FocusText is { } focusText)
        {
            // One part of a skill (e.g. a "Choose one of" option)
            AddRow(null, new CardText(focusText), pickable: false);
        }
        else if(detail.Focus is { } focus)
        {
            // One effect, whatever its kind (e.g. the effect a card stands for in a list to pick from)
            AddRow(focus, interpreter.TextOf(focus), pickable: false);
        }
        else
        {
            var buttons = this.DependOn<ISkillButtons>(SkillButtons.ManuallyActivated);
            var own = detail.AllSkills.Except(detail.GrantedSkills).ToHashSet(ReferenceEqualityComparer.Instance);
            foreach(var skill in detail.AllSkills)
            {
                if(!IncludeAttacks && skill is AttackSkill) continue;
                bool pickable = gate is not null && buttons.HasButton(skill, detail);
                // Granted skills read in the GrantedSkillsPart, unless they're used from here
                if(!own.Contains(skill) && !pickable) continue;
                var text = interpreter.TextOf(skill);
                // A skill with no text is left out, unless it's used from here: then it reads its name
                if(text.Parts.Count == 0)
                {
                    if(!pickable) continue;
                    text = new CardText(SkillKindInterpreter.Instance.Describe(skill));
                }
                AddRow(skill, text, pickable);
            }
            // What the card does besides its skills (e.g. a YuGiOh monster's own Special Summon), read like a skill
            foreach(var action in this.DependOn<IDetailActions?>(null)?.ActionsOf(detail) ?? [])
            {
                AddRow(action.Skill, action.Text, pickable: gate is not null, action.ButtonLabel);
            }
            if(shown.Count == 0 && !detail.AllSkills.Except(detail.GrantedSkills).Any() && NoSkillsText.Length > 0)
                AddRow(null, new CardText(NoSkillsText), pickable: false);
        }

        Visible = shown.Count > 0;
        Refresh();
    }

    private void AddRow(ISkill? skill, CardText text, bool pickable, string? buttonLabel = null)
    {
        var style = new StyleBoxFlat
        {
            BgColor = TextRowColor,
            ContentMarginLeft = RowPadding, ContentMarginRight = RowPadding,
            ContentMarginTop = RowPadding, ContentMarginBottom = RowPadding,
        };
        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Pass };
        panel.AddThemeStyleboxOverride("panel", style);
        var label = new RichTextLabel { FitContent = true, ScrollActive = false, BbcodeEnabled = false, MouseFilter = MouseFilterEnum.Pass };
        label.AddThemeFontSizeOverride("normal_font_size", FontSize);
        panel.AddChild(label);
        rows.AddChild(panel);

        var row = new Row(skill!, panel, style, pickable && skill is not null, [], buttonLabel);
        CardTextWriter.Write(label, text, KeywordColor, row.Keywords, this.DependOn<ITextIcons>(NoTextIcons.Instance), Mathf.RoundToInt(FontSize * IconScale));
        label.MetaClicked += meta => OnKeyword(row, meta);
        // A tap on a keyword opens it and doesn't pick the row
        label.MetaHoverStarted += _ => row.OverKeyword = true;
        label.MetaHoverEnded += _ => row.OverKeyword = false;
        if(row.Pickable) panel.GuiInput += input => OnRowInput(row, input);
        shown.Add(row);
    }

    private void OnKeyword(Row row, Variant meta)
    {
        if(CardTextWriter.KeywordOf(meta, row.Keywords) is { } keyword) popup.ShowKeyword(keyword, GetViewport().GetMousePosition());
    }

    private void OnRowInput(Row row, InputEvent input)
    {
        if(input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } || row.OverKeyword || !CanUse(row)) return;
        picked = picked.IsSame(row) ? null : row;
        Refresh();
    }

    private void OnActivate()
    {
        if(detail is null || gate is null || picked is null || !gate.CanActivate(detail.Card, detail.From, picked.Skill)) return;
        gate.Activate(detail.Card, detail.From, picked.Skill);
    }

    // Whether the row's skill can be activated now: only then can its row be picked
    private bool CanUse(Row row) => row.Pickable && detail is not null && gate is not null && gate.CanActivate(detail.Card, detail.From, row.Skill);

    // Rows that can be used now take taps (the picked one darker); the others only read. A pick that can't be used any
    // more is dropped. Activate shows while a skill is picked.
    private void Refresh()
    {
        if(picked is not null && !CanUse(picked)) picked = null;
        foreach(var row in shown)
        {
            bool usable = CanUse(row);
            row.Panel.MouseFilter = usable ? MouseFilterEnum.Stop : MouseFilterEnum.Pass;
            row.Style.BgColor = !usable ? TextRowColor : row.IsSame(picked) ? PickedColor : PickableColor;
        }
        activate.Visible = picked is not null;
        activate.Text = picked?.ButtonLabel ?? activateText;
        activate.Disabled = picked is null;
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
