using System.Collections.Generic;

/// <summary>Vanguard's tab: the profile's decks, or the trial decks when no profile is loaded.</summary>
public partial class VanguardTab : PickingGameTab<DeckChoice, OpponentType>
{
    DataManager data = null!;

    public override void _Ready()
    {
        data = DataManager.Get(this);
        data.ProfileChanged += ListDecks;
        base._Ready();
    }

    public override void _ExitTree()
    {
        data.ProfileChanged -= ListDecks;
    }

    protected override IEnumerable<DeckChoice> Decks() => data.GetDeckChoices();
    protected override OpponentType RandomOpponent() => SessionHelper.SelectRandomOpponent();
    protected override void Play(DeckChoice deck, OpponentType opponent) => GUIManager.Get(this).PlayVanguardGame(deck.Build(), opponent);
}
