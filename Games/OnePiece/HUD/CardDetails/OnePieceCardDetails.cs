using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.Common.Attributes;
using Godot;

/// <summary>
/// One Piece's card details: fills the card's values (%CardName, %Number, %Cost, %Power, %Counter, %Life, %Colors,
/// %Attribute, %Types), each hidden on a card without it. Skills read as printed, keywords linked (SkillListPart).
/// </summary>
public partial class OnePieceCardDetails : CardDetailsView
{
    protected override ISkillTextInterpreter SkillText => PrintedTextInterpreter.Instance;

    protected override void ShowValues(CardDetail detail)
    {
        var card = (OnePieceCard)detail.Card;
        var unit = card as OnePieceUnitCard;
        SetValue(GetNode<Label>("%CardName"), NameOf(card));
        SetValue(GetNode<LabelValueContainer>("%Number"), card.CardNumber);
        SetValue(GetNode<LabelValueContainer>("%Cost"), (card as IHasCost)?.Cost.ToString());
        SetValue(GetNode<LabelValueContainer>("%Power"), unit?.Power.ToString());
        SetValue(GetNode<LabelValueContainer>("%Counter"), card is OnePieceCharacterCard { Counter: > 0 and var counter } ? $"+{counter}" : null);
        SetValue(GetNode<LabelValueContainer>("%Life"), (card as OnePieceLeaderCard)?.Life.ToString());
        SetValue(GetNode<LabelValueContainer>("%Colors"), Listed((unit?.Colors ?? (card as OnePieceActivatableCard)?.Colors ?? []).Select(color => Words(color))));
        SetValue(GetNode<LabelValueContainer>("%Attribute"), unit is null ? null
            : Listed(System.Enum.GetValues<OnePieceAttribute>().Where(attribute => unit.Attribute.HasFlag(attribute)).Select(attribute => Words(attribute))));
        SetValue(GetNode<LabelValueContainer>("%Types"), Listed(card.Types.Select(type => type.GetEnumName())));
    }

    private static string? Listed(IEnumerable<string> values) => string.Join(", ", values) is { Length: > 0 } text ? text : null;

    // ArC's card name ends with its number, telling apart the cards of one character
    private static string NameOf(OnePieceCard card)
    {
        var number = $"-{card.CardNumber}";
        return card.Name.EndsWith(number) ? card.Name[..^number.Length] : card.Name;
    }
}
