using ArC.CardGames.Vanguard;
using Godot;

/// <summary>
/// Vanguard's card details: fills a unit's values (%Grade, %Power, %Critical, %Guard, %UnitType, %SkillIcon). Skills
/// read as their names (SkillKindInterpreter) until the rewritten ArC's skills have a Vanguard text.
/// </summary>
public partial class VanguardCardDetails : CardDetailsView
{
    [Export] public string NormalUnitLabel { get; set; } = "Normal Unit";
    [Export] public string TriggerUnitLabel { get; set; } = "Trigger Unit";

    protected override void ShowValues(CardDetail detail)
    {
        var unit = detail.Card as VanguardCard;
        SetValue(GetNode<LabelValueContainer>("%Grade"), unit?.Grade.ToString());
        SetValue(GetNode<LabelValueContainer>("%Power"), unit?.Power.ToString());
        SetValue(GetNode<LabelValueContainer>("%Critical"), unit?.Critical.ToString());
        SetValue(GetNode<LabelValueContainer>("%Guard"), unit?.Guard.ToString());
        SetValue(GetNode<LabelValueContainer>("%UnitType"),
            unit is null ? null : unit.Trigger == VanguardTrigger.NONE ? string.Empty : Words(unit.Trigger),
            unit?.Trigger == VanguardTrigger.NONE ? NormalUnitLabel : TriggerUnitLabel);
        SetValue(GetNode<LabelValueContainer>("%SkillIcon"), unit is null || unit.Skill == VanguardCardSkill.NONE ? null : Words(unit.Skill));
    }
}
