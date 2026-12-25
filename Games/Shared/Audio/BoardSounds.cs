using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Flow;
using ArC.CardGames.Setup;

/// <summary>
/// Which sounds the game's events play, one list per game. Each is played in step with the board (ArC runs ahead of
/// what is shown). Sounds of the player's own input stay with that input; a move's sound is in
/// <see cref="MoveRules.Sound{TReason}"/>.
/// <code>
/// sounds.Common()
///     .On&lt;PhaseStartedEvent&gt;(MySfx.PhaseChange, started => started.Phase is AttackPhase)
///     .On&lt;CardsMovedEvent&gt;(MySfx.Discard, moved => moved.To is DropZone, moved => moved.PlayArea);
/// </code>
/// </summary>
public sealed class BoardSounds : IDisposable
{
    readonly EventBus eventBus;
    readonly Presenter presenter;
    readonly SfxBus sfx;
    readonly PlayAreaBase playerArea;
    readonly PlayAreaBase opponentArea;
    readonly Func<PlayerProfile, BoardSide> sideOf;
    readonly List<IDisposable> subscriptions = [];

    public BoardSounds(EventBus eventBus, Presenter presenter, SfxBus sfx, PlayAreaBase playerArea, PlayAreaBase opponentArea, Func<PlayerProfile, BoardSide> sideOf)
    {
        this.eventBus = eventBus;
        this.presenter = presenter;
        this.sfx = sfx;
        this.playerArea = playerArea;
        this.opponentArea = opponentArea;
        this.sideOf = sideOf;
    }

    /// <summary>
    /// Plays <paramref name="cue"/> for every <typeparamref name="TEvent"/> that <paramref name="when"/> accepts (all,
    /// without it), as the side of the play area <paramref name="where"/> names (both sides, without it).
    /// </summary>
    public BoardSounds On<TEvent>(SfxCue cue, Func<TEvent, bool>? when = null, Func<TEvent, PlayAreaBase?>? where = null)
        where TEvent : IGameEvent
    {
        subscriptions.Add(eventBus.Subscribe<TEvent>(happened =>
        {
            if(when is null || when(happened)) Play(cue, where?.Invoke(happened));
            return Task.CompletedTask;
        }));
        return this;
    }

    /// <summary>
    /// Plays <paramref name="player"/> for every <typeparamref name="TEvent"/> of the player on this screen and
    /// <paramref name="opponent"/> for the other's, <paramref name="by"/> telling whose it is.
    /// </summary>
    public BoardSounds On<TEvent>(SfxCue player, SfxCue opponent, Func<TEvent, PlayerProfile> by, Func<TEvent, bool>? when = null)
        where TEvent : IGameEvent
    {
        subscriptions.Add(eventBus.Subscribe<TEvent>(happened =>
        {
            if(when is not null && !when(happened)) return Task.CompletedTask;
            var side = sideOf(by(happened));
            Play(side == BoardSide.Player ? player : opponent, side);
            return Task.CompletedTask;
        }));
        return this;
    }

    /// <summary>The sounds every game makes: a draw, a shuffle.</summary>
    public BoardSounds Common() => this
        .On<CardsMovedEvent>(CommonSfx.Draw, moved => IsDraw(moved) && moved.Reason is DrawRequest, moved => moved.PlayArea)
        .On<DeckShuffledEvent>(CommonSfx.Shuffle, where: shuffled => AreaOf(shuffled.Deck));

    /// <summary>The play area <paramref name="zone"/> belongs to; null for a shared zone.</summary>
    public PlayAreaBase? AreaOf(ICardSpace zone)
        => playerArea.Owns(zone) ? playerArea
        : opponentArea.Owns(zone) ? opponentArea
        : null;

    /// <summary>Cards from the deck into the hand (a draw, whatever its reason).</summary>
    public static bool IsDraw(CardsMovedEvent moved) => moved is { From: Deck, To: Hand };

    private void Play(SfxCue cue, PlayAreaBase? area)
    {
        Play(cue, area is null ? BoardSide.Both : area.IsSame(playerArea) ? BoardSide.Player : BoardSide.Opponent);
    }

    private void Play(SfxCue cue, BoardSide side) => presenter.Enqueue(side, () => sfx.Play(cue, side));

    public void Dispose()
    {
        foreach(var subscription in subscriptions) subscription.Dispose();
        subscriptions.Clear();
    }
}
