using System.Linq;
using ArC.CardGames.WeissSchwarz;
using Godot;

/// <summary>Weiss Schwarz's card details: fills the card's values (%Level, %Cost, %Power, %Soul, %CardType); skills read as printed, keywords linked (PrintedTextInterpreter, SkillListPart).</summary>
public partial class WeissSchwarzCardDetails : CardDetailsView
{
    protected override ISkillTextInterpreter SkillText => PrintedTextInterpreter.Instance;

    protected override void ShowValues(CardDetail detail)
    {
        var character = detail.Card as WeissSchwarzCharacterCard;
        SetValue(GetNode<LabelValueContainer>("%Level"), (detail.Card as IHasLevel)?.Level.ToString());
        SetValue(GetNode<LabelValueContainer>("%Cost"), (detail.Card as IHasStockCost)?.Cost.ToString());
        SetValue(GetNode<LabelValueContainer>("%Power"), character?.Power.ToString());
        SetValue(GetNode<LabelValueContainer>("%Soul"), character?.Soul.ToString());
        SetValue(GetNode<LabelValueContainer>("%CardType"), character is null ? null : string.Join(", ", character.Traits.Select(trait => trait.Name)));
    }
}
