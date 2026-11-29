using System.Linq;
using ArC.CardGames.Hololive;
using ArC.Common.Attributes;
using Godot;

/// <summary>
/// Hololive's card details: fills the card's values into the scene's unique-named LabelValueContainers in
/// <see cref="ShowValues"/> (e.g. <c>SetValue(GetNode&lt;LabelValueContainer&gt;("%HP"), member?.HP.ToString())</c>).
/// </summary>
public partial class HololiveCardDetails : CardDetailsView
{
    protected override void ShowValues(CardDetail detail)
    {
        var unit = detail.Card as HololiveMemberCard;
        SetValue(GetNode<LabelValueContainer>("%HP"), unit?.HP.ToString());
        SetValue(GetNode<LabelValueContainer>("%Level"), unit?.Level.GetEnumName());
        SetValue(GetNode<Label>("%Colors"), string.Join(',', unit?.Colors.Select(c => c.GetEnumName()) ?? []));
        SetValue(GetNode<Label>("%Tags"), string.Join(',', unit?.Tags.Select(c => $"#{c.GetEnumName()}") ?? []));
    }
}
