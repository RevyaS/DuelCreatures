using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Vanguard's card details: fills a unit's values (%Grade, %Power, %Critical, %Guard, %UnitType, %SkillIcon). Skills
/// read as printed, keywords linked (PrintedTextInterpreter, SkillListPart), with <see cref="Icons"/>. A G unit that strode
/// has its heart in a tab beside it, a vanguard in Legion its mate (after a stride, both).
/// </summary>
public partial class VanguardCardDetails : CardDetailsView
{
    [Export] public string NormalUnitLabel { get; set; } = "Normal Unit";
    /// <summary>A trigger unit's text; {0} is the trigger ("Critical").</summary>
    [Export] public string TriggerUnitFormat { get; set; } = "Trigger Unit: {0}";

    [Export] public string GUnitLabel { get; set; } = "G Unit";
    [Export] public string GGuardianLabel { get; set; } = "G Guardian";

    [ExportGroup("Tabs")]
    /// <summary>The tab of the unit itself, when there's another beside it.</summary>
    [Export] public string UnitTab { get; set; } = "Unit";
    /// <summary>The tab of the vanguard under a G unit.</summary>
    [Export] public string HeartTab { get; set; } = "Heart";
    /// <summary>The tab of the card a vanguard is in Legion with.</summary>
    [Export] public string MateTab { get; set; } = "Mate";

    /// <summary>The icons in skill texts (VanguardTextIcons.tres).</summary>
    [Export] public VanguardTextIcons? Icons { get; set; }

    protected override ITextIcons TextIcons => Icons ?? throw new InvalidOperationException($"{GetPath()}: set {nameof(Icons)} (VanguardTextIcons.tres)");

    protected override ISkillTextInterpreter SkillText => PrintedTextInterpreter.Instance;

    protected override IReadOnlyList<DetailTab> TabsOf(CardDetail detail)
    {
        if(detail.InPlay is not { } unit) return [];
        var others = new[] { (Title: HeartTab, Pile: unit.Attached(VanguardAttachments.Heart)), (Title: MateTab, Pile: unit.Attached(VanguardAttachments.Mate)) }
            .Where(tab => !tab.Pile.IsEmpty)
            .Select(tab => new DetailTab(tab.Title, new(tab.Pile.Cards.Single(), tab.Pile, [])))
            .ToList();
        return others.Count == 0 ? [] : [ new(UnitTab, detail), ..others ];
    }

    protected override void ShowValues(CardDetail detail)
    {
        var unit = detail.Card as VanguardCard;
        SetValue(GetNode<LabelValueContainer>("%Grade"), unit?.Grade.ToString());
        SetValue(GetNode<LabelValueContainer>("%Power"), unit?.Power.ToString());
        SetValue(GetNode<LabelValueContainer>("%Critical"), unit?.Critical.ToString());
        SetValue(GetNode<LabelValueContainer>("%Guard"), unit?.Guard.ToString());
        SetValue(GetNode<Label>("%UnitType"), unit switch
        {
            null => null,
            VanguardGUnitCard => GUnitLabel,
            VanguardGGuardianCard => GGuardianLabel,
            { Trigger: VanguardTrigger.NONE } => NormalUnitLabel,
            _ => string.Format(TriggerUnitFormat, Words(unit.Trigger)),
        });
        SetValue(GetNode<Label>("%SkillIcon"), unit is null || unit.Skill == VanguardCardSkill.NONE ? null : Words(unit.Skill));
    }
}
