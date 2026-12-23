using System.Collections.Generic;

/// <summary>YuGiOh's tab: the fixed decks (no YuGiOh decks in the profile yet).</summary>
public partial class YuGiOhTab : PickingGameTab<YuGiOhDeckChoice, YuGiOhOpponentType>
{
    protected override IEnumerable<YuGiOhDeckChoice> Decks() => YuGiOhDeckChoice.All;
    protected override YuGiOhOpponentType RandomOpponent() => YuGiOhOpponents.Random();
    protected override void Play(YuGiOhDeckChoice deck, YuGiOhOpponentType opponent) => GUIManager.Get(this).PlayYuGiOhGame(deck.Build(), opponent);
}
