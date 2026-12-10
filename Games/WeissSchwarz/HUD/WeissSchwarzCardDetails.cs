using System.Linq;
using ArC.CardGames.YuGiOh;
using Godot;

/// <summary>Weiss Schwarz's card details: skills read as printed, keywords linked (PrintedTextInterpreter, SkillListPart).</summary>
public partial class WeissSchwarzCardDetails : CardDetailsView
{
    protected override ISkillTextInterpreter SkillText => PrintedTextInterpreter.Instance;

    protected override void ShowValues(CardDetail detail)
    {

    }
}
