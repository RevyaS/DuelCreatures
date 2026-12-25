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
    public TProvider Player { get; } = player;
    public TPlayArea PlayArea => Player.PlayArea;
    public TPlayArea OpponentPlayArea => Player.OpponentPlayArea;
    public TSession Session => Player.Session;

    /// <summary>Whether the player takes the first turn (decided as the game starts, before the mulligan).</summary>
    public bool GoesFirst => Session.IsPlayAreaOf(PlayArea, Session.StartingPlayer);

    public InputBoard Board => Player.InputBoard;
    /// <summary>The board's presentation, e.g. to play a sound as the player acts.</summary>
    public PresentationContext Presentation => Player.Presentation;
    public Node DialogParent => Player;
    /// <summary>The list of a listing zone's cards.</summary>
    public CardList CardList => Player.CardListComponent;
    /// <summary>The shared input views: the field selection screen, the card selection screen, the swipe-up picker.</summary>
    public InputViews Views => Player.Views;
    /// <summary>The player's skills being used (e.g. the card a skill's options are shown on).</summary>
    public ResolvingSkills ResolvingSkills => Player.ResolvingSkills;

    public void ShowDetails(CardDetail detail) => Player.CardDetails.Show(detail);

    /// <summary>
    /// What <paramref name="card"/> can do where it is, in the bubble pointing at it (%CardBubble); the scope's
    /// Activatable and Commands say what that is.
    /// </summary>
    public void ShowBubble(CardBase card, ICardSpace zone)
    {
        var node = ViewOf(zone).FindCardNode(card) ?? throw new System.InvalidOperationException($"{card.Name} isn't shown in {zone}");
        Bubble.Show(new CardDetail(card, zone, []), node);
    }

    public void HideBubble() => Bubble.Hide();

    CardBubble Bubble => Views.CardBubble ?? throw new System.InvalidOperationException($"{Player.GetPath()} has no %CardBubble: add the game's {nameof(CardBubble)} scene to its HUD");

    public IZoneView ViewOf(ICardSpace zone) => Board.ViewOf(zone);
}
