using System.Collections.Generic;
using ArC.CardGames.OnePiece;

/// <summary>
/// The human player of One Piece (see InputProvider for what every game does). It answers the questions about cards with
/// the shared screens. The main phase, the block step and the counter step have no strategy yet, so they throw (Act).
/// </summary>
public partial class OnePieceInputProvider : InputProvider<OnePieceGameSession, OnePiecePlayArea, OnePieceBoardView>
{
    /// <summary>The location tags on cards offered to pick (OnePieceCardTags.tres).</summary>
    [Godot.Export] public OnePieceCardTags CardTags { get; set; } = null!;
    protected override CardIndicators? LocationTags => CardTags;

    // Made once the game is shown
    OnePieceInput Input = null!;

    protected override void OnShown(ArcDriver driver, OnePieceGameSession session)
    {
        Input = new(this, CardTags);
        // Each player's status bar, at their edge of the screen
        var (player, opponent) = Board.AreasOf(session);
        GetNode<OnePieceStatusBar>("%PlayerStatus").Follow(player, driver);
        GetNode<OnePieceStatusBar>("%OpponentStatus").Follow(opponent, driver);
    }

    protected override IEnumerable<IQuestionStrategy> QuestionStrategies() =>
    [
        new FieldCardQuestionStrategy(Views.FieldSelect, Input.OnField),
        new CardSelectQuestionStrategy(Views.CardSelect, Input.TagOf),
    ];
}
