using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>Zones: tapped on the enlarged field.</summary>
public sealed class ZoneQuestionStrategy(FieldSelectScreen screen) : QuestionStrategy<ICardSpace>
{
    public override Task<IReadOnlyList<ICardSpace>> Answer(Choosing<ICardSpace> question) => screen.ChooseZones(question);
}
