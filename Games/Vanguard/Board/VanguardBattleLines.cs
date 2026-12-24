using System.Collections.Generic;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;

/// <summary>Vanguard's battle lines (see BattleLines): a boosted attack also has a line from the booster to the unit it boosts.</summary>
public partial class VanguardBattleLines : BattleLines
{
    protected override IEnumerable<ICardSpace> SupportersOf(Battle battle) => battle is VanguardBattle { Booster: { } booster } ? [ booster ] : [];
}
