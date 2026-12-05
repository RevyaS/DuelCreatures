using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Hololive;
using ArC.CardGames.Rules;
using ArC.Common.Attributes;
using Godot;
using Effect = ArC.CardGames.Skills.Effect;

/// <summary>
/// Hololive's card details: fills the card's values into the scene's unique-named nodes in <see cref="ShowValues"/>
/// (%HP, %Level, %BatonPass, %Colors, %Tags), each optional: a layout that shows the card itself may leave them out.
/// A support played from the hand has its effect as a button there (pressing it plays the card, when the game offers it).
/// A layout showing the card big (an %Inspected HololiveInspectedCard) takes its size from <see cref="CardScale"/>, so
/// it's set where the layout is instanced.
/// </summary>
public partial class HololiveCardDetails : CardDetailsView
{
    float cardScale = 0.7f;

    /// <summary>Skills read as printed on the card (Skill.Text); one with no text isn't listed.</summary>
    [Export] public bool PrintedSkillText { get; set; }

    protected override ISkillTextInterpreter SkillText => PrintedSkillText ? PrintedTextInterpreter.Instance : base.SkillText;

    /// <summary>The size of the card shown big (%Inspected, if the layout has it), a ratio of the card component's own size.</summary>
    [Export(PropertyHint.Range, "0.05, 2.0, 0.01, or_greater")]
    public float CardScale
    {
        get => cardScale;
        set
        {
            cardScale = value;
            if(IsInsideTree()) ApplyCardScale();
        }
    }

    public override void _Ready()
    {
        base._Ready();
        ApplyCardScale();
    }

    // Shown big, the details keep the card's size (and the cards stacked behind it) wherever they go
    public override Rect2? OwnBounds => GetNodeOrNull<HololiveInspectedCard>("%Inspected")?.Bounds;

    private void ApplyCardScale()
    {
        if(GetNodeOrNull<HololiveInspectedCard>("%Inspected") is { } inspected) inspected.CardScale = cardScale;
    }

    /// <summary>How cheers of any colour read in a cost.</summary>
    [Export] public string ColorlessText { get; set; } = "Colorless";
    /// <summary>A cost of no cheers.</summary>
    [Export] public string NoCostText { get; set; } = "None";

    protected override void ShowValues(CardDetail detail)
    {
        var unit = detail.Card as HololiveMemberCard;
        if(GetNodeOrNull<LabelValueContainer>("%HP") is { } hp) SetValue(hp, unit?.HP.ToString());
        if(GetNodeOrNull<LabelValueContainer>("%Level") is { } level) SetValue(level, unit?.Level.GetEnumName());
        if(GetNodeOrNull<LabelValueContainer>("%BatonPass") is { } batonPass) SetValue(batonPass, unit is null ? null : CostText(unit.BatonPassCost));
        if(GetNodeOrNull<Label>("%Colors") is { } colors) SetValue(colors, string.Join(',', unit?.Colors.Select(c => c.GetEnumName()) ?? []));
        if(GetNodeOrNull<Label>("%Tags") is { } tags) SetValue(tags, string.Join(',', unit?.Tags.Select(c => $"#{c.GetEnumName()}") ?? []));
    }

    public override bool HasButton(ISkill skill, CardDetail detail)
        => base.HasButton(skill, detail)
        || skill is Effect && detail.Card is HololiveActivatedSupportCard && detail.From is Hand;

    // "1 White, 1 Colorless"; "None" when free
    private string CostText(CheerCost cost)
    {
        IEnumerable<(int Count, HololiveColor? Color)> parts =
        [
            (cost.White, HololiveColor.WHITE), (cost.Green, HololiveColor.GREEN), (cost.Red, HololiveColor.RED),
            (cost.Blue, HololiveColor.BLUE), (cost.Colorless, null),
        ];
        var text = string.Join(", ", parts.Where(part => part.Count > 0)
            .Select(part => $"{part.Count} {part.Color?.GetEnumName() ?? ColorlessText}"));
        return text.Length > 0 ? text : NoCostText;
    }
}
