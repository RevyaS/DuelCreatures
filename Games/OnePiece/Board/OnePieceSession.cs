using System;
using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Setup;

/// <summary>A One Piece game against a deck bot (OnePieceOpponents; see GameSessionScreen).</summary>
public partial class OnePieceSession : GameSessionScreen<OnePieceGameSession, OnePiecePlayArea, OnePieceBoardView, OnePieceInputProvider>
{
    // Set by the main screen before the scene enters the tree; the defaults are for running the scene alone (F6)
    DeckChoice<OnePieceDeckBuilder> playerDeck = new("Jewelry Bonney (ST-24)", () => OnePieceDeckFactory.JewelryBonney_ST24);
    OnePieceOpponentType opponent = OnePieceOpponents.Random();

    public void Initialize(DeckChoice<OnePieceDeckBuilder> playerDeck, OnePieceOpponentType opponent)
    {
        this.playerDeck = playerDeck;
        this.opponent = opponent;
    }

    protected override OnePieceGameSession Build(IPlayerInput player)
        => new OnePieceSessionBuilder()
            .Player1(new(playerDeck.Build()), _ => player)
            .Player2(OnePieceOpponents.ProfileOf(opponent), services => OnePieceOpponents.Create(opponent, Difficulty, services))
            .WithLogger(new GodotLogger())
            .Build().Session;

    protected override BoardSleeves SleevesFrom(PlayerSleeves sleeves) => sleeves.ForBoard<OnePieceCard>();

    // The same deck again, against a random opponent
    protected override void PlayNextGame() => GUIManager.Get(this).PlayOnePieceGame(playerDeck, OnePieceOpponents.Random());

    protected override IEnumerable<ChoiceDialog.Choice> DeckChoices() => DataManager.Get(this).Decks.Choices(DataManager.Get(this).Decks.OnePiece)
        .Select(deck => new ChoiceDialog.Choice(deck.Label, () => GUIManager.Get(this).PlayOnePieceGame(deck, OnePieceOpponents.Random()), !deck.Playable));
}
