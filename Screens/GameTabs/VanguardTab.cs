using System.Collections.Generic;

/// <summary>Vanguard's tab: the profile's decks, or the trial decks when no profile is loaded.</summary>
public partial class VanguardTab : PickingGameTab<DeckChoice, VanguardOpponentType>
{
    DataManager data = null!;

    public override void _Ready()
    {
        data = DataManager.Get(this);
        data.Profiles.Changed += ListDecks;
        base._Ready();
    }

    public override void _ExitTree()
    {
        data.Profiles.Changed -= ListDecks;
    }

    protected override IEnumerable<DeckChoice> Decks() => data.Decks.Choices();
    protected override VanguardOpponentType RandomOpponent() => VanguardOpponents.Random();
    protected override void Play(DeckChoice deck, VanguardOpponentType opponent) => GUIManager.Get(this).PlayVanguardGame(deck.Build(), opponent);
}
