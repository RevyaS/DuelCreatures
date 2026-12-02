using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Hololive;
using ArC.CardGames.Rules;
using ArC.Common.Attributes;
using Godot;
using Effect = ArC.CardGames.Skills.Effect;

/// <summary>
/// Hololive's card details: fills the card's values into the scene's unique-named LabelValueContainers in
/// <see cref="ShowValues"/> (e.g. <c>SetValue(GetNode&lt;LabelValueContainer&gt;("%HP"), member?.HP.ToString())</c>).
/// A support played from the hand has its effect as a button there (pressing it plays the card, when the game offers it).
/// </summary>
public partial class HololiveCardDetails : CardDetailsView
{
    /// <summary>How cheers of any colour read in a cost.</summary>
    [Export] public string ColorlessText { get; set; } = "Colorless";
    /// <summary>A cost of no cheers.</summary>
    [Export] public string NoCostText { get; set; } = "None";

    protected override void ShowValues(CardDetail detail)
    {
        var unit = detail.Card as HololiveMemberCard;
        SetValue(GetNode<LabelValueContainer>("%HP"), unit?.HP.ToString());
        SetValue(GetNode<LabelValueContainer>("%Level"), unit?.Level.GetEnumName());
        SetValue(GetNode<LabelValueContainer>("%BatonPass"), unit is null ? null : CostText(unit.BatonPassCost));
        SetValue(GetNode<Label>("%Colors"), string.Join(',', unit?.Colors.Select(c => c.GetEnumName()) ?? []));
        SetValue(GetNode<Label>("%Tags"), string.Join(',', unit?.Tags.Select(c => $"#{c.GetEnumName()}") ?? []));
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
