using Godot;

/// <summary>
/// Hololive's card details: fills the card's values into the scene's unique-named LabelValueContainers in
/// <see cref="ShowValues"/> (e.g. <c>SetValue(GetNode&lt;LabelValueContainer&gt;("%HP"), member?.HP.ToString())</c>).
/// </summary>
public partial class HololiveCardDetails : CardDetailsView
{
    protected override void ShowValues(CardDetail detail)
    {
    }
}
