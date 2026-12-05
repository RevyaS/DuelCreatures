using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// What every game's strategies and prompts work with: the player, the board's input, the shared screens and the HUD,
/// read from the input provider (so they're always its current ones). A game's input derives from it and adds its own
/// screens and state.
/// </summary>
public abstract class GameInput<TProvider, TSession, TPlayArea, TBoardView>(TProvider player)
    where TProvider : InputProvider<TSession, TPlayArea, TBoardView>
    where TSession : GameSession
    where TPlayArea : PlayAreaBase
    where TBoardView : BoardView<TSession, TPlayArea>
{
    /// <summary>The player being asked.</summary>
    public TProvider Player { get; } = player;
    public TPlayArea PlayArea => Player.PlayArea;
    public TPlayArea OpponentPlayArea => Player.OpponentPlayArea;
    /// <summary>The game being played.</summary>
    public TSession Session => Player.Session;

    /// <summary>Whether the player takes the first turn (the starting player is drawn once, before the mulligan).</summary>
    public bool GoesFirst => ReferenceEquals(Session.PlayAreaOf(Session.GetStartingPlayer()), PlayArea);

    public InputBoard Board => Player.InputBoard;
    /// <summary>The board's presentation, e.g. to play a sound as the player acts.</summary>
    public PresentationContext Presentation => Player.Presentation;
    public Node DialogParent => Player;
    /// <summary>The list of a listing zone's cards; also where cards are picked by dragging one out (Prompts.DragOutOfCardList).</summary>
    public CardList CardList => Player.CardListComponent;
    /// <summary>The shared input screens: the field selection screen, the card selection screen, the swipe-up picker.</summary>
    public InputScreens Screens => Player.Screens;
    /// <summary>The player's skills being used (e.g. the card a skill's options are shown on).</summary>
    public ResolvingSkills ResolvingSkills => Player.ResolvingSkills;

    /// <summary>Shows a card's details.</summary>
    public void ShowDetails(CardDetail detail) => Player.CardDetails.Show(detail);

    /// <summary>The view showing <paramref name="zone"/>.</summary>
    public IZoneView ViewOf(ICardSpace zone) => Board.ViewOf(zone);
}
