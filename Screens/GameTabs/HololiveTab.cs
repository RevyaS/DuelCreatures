using System.Collections.Generic;

/// <summary>Hololive's tab: the fixed decks (no Hololive decks in the profile yet).</summary>
public partial class HololiveTab : PickingGameTab<HololiveDeckChoice, HololiveOpponentType>
{
    protected override IEnumerable<HololiveDeckChoice> Decks() => HololiveDeckChoice.All;
    protected override HololiveOpponentType RandomOpponent() => HololiveOpponents.Random();
    protected override void Play(HololiveDeckChoice deck, HololiveOpponentType opponent) => GUIManager.Get(this).PlayHololiveGame(deck, opponent);
}
