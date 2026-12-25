using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Rules;
using ArC.Common.Attributes;
using Godot;
using Effect = ArC.CardGames.Skills.Effect;

/// <summary>
/// Hololive's card details: fills the card's values (%HP, %Level, %BatonPass, %Colors, %Tags; hidden on a card without
/// them). A support in the hand has its effect as a button there: pressing it plays the card.
/// </summary>
public partial class HololiveCardDetails : CardDetailsView
{
    /// <summary>Skills read as printed on the card (Skill.Text); one with no text isn't listed.</summary>
    [Export] public bool PrintedSkillText { get; set; }

    protected override ISkillTextInterpreter SkillText => PrintedSkillText ? PrintedTextInterpreter.Instance : base.SkillText;

    /// <summary>How cheers of any colour read in a cost.</summary>
    [Export] public string ColorlessText { get; set; } = "Colorless";
    /// <summary>A cost of no cheers.</summary>
    [Export] public string NoCostText { get; set; } = "None";

    // The supports on a member, then the members it bloomed from, the latest first; its cheers show on the board
    public override IEnumerable<CardBase> AttachedTo(CardInPlay card) => card.Card is not HololiveMemberCard ? [] :
    [
        ..card.Attached(HololiveAttachments.Supports).Cards,
        ..card.Attached(HololiveAttachments.Stack).Cards.Reverse(),
    ];

    protected override void ShowValues(CardDetail detail)
    {
        var unit = detail.Card as HololiveMemberCard;
        SetValue(GetNode<LabelValueContainer>("%HP"), unit?.HP.ToString());
        SetValue(GetNode<LabelValueContainer>("%Level"), unit?.Level.GetEnumName());
        SetValue(GetNode<LabelValueContainer>("%BatonPass"), unit is null ? null : CostText(unit.BatonPassCost));
        SetValue(GetNode<Label>("%Colors"), unit is null ? null : string.Join(", ", unit.Colors.Select(c => c.GetEnumName())));
        SetValue(GetNode<Label>("%Tags"), unit is null ? null : string.Join(", ", unit.Tags.Select(c => $"#{c.GetEnumName()}")));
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
