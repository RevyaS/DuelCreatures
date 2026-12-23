using System;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// Shows that cards were looked at (e.g. the top 3 of a deck), in step with the board, which waits meanwhile: the
/// player's own look shows their faces (%Cards), the opponent's only how many (%Text). Laid out in LookedAtPanel.tscn.
/// </summary>
public partial class LookedAtPanel : Control
{
    /// <summary>The player looked: {0} is how many cards.</summary>
    [Export] public string PlayerText { get; set; } = "You look at {0} card(s)";
    /// <summary>The opponent looked: {0} is how many cards.</summary>
    [Export] public string OpponentText { get; set; } = "Your opponent looked at {0} card(s)";
    /// <summary>Seconds it stays shown.</summary>
    [Export] public float HoldTime { get; set; } = 1.5f;
    /// <summary>Seconds more for each face shown, to read it.</summary>
    [Export] public float HoldTimePerCard { get; set; } = 0.4f;

    Label text = null!;
    SelectionGrid cards = null!;
    IDisposable? subscription;

    public override void _Ready()
    {
        text = GetNode<Label>("%Text");
        cards = GetNode<SelectionGrid>("%Cards");
        Hide();
    }

    /// <summary>Shows the looks of <paramref name="session"/>; the player's are those of <paramref name="playArea"/>'s owner.</summary>
    public void Bind(GameSession session, PlayAreaBase playArea, PresentationContext presentation)
    {
        subscription?.Dispose();
        subscription = session.EventBus.Subscribe<CardsLookedAtEvent>(looked =>
        {
            var mine = ReferenceEquals(session.PlayAreaOf(looked.Player), playArea);
            presentation.Present(() => ShowLook(looked, mine));
        });
    }

    private async Task ShowLook(CardsLookedAtEvent looked, bool mine)
    {
        text.Text = string.Format(mine ? PlayerText : OpponentText, looked.Cards.Count);
        cards.Visible = mine;
        if(mine) cards.Show(looked.Cards);
        Show();
        MoveToFront();
        await ToSignal(GetTree().CreateTimer(HoldTime + (mine ? HoldTimePerCard * looked.Cards.Count : 0)), SceneTreeTimer.SignalName.Timeout);
        Hide();
        cards.Clear();
    }

    public override void _ExitTree()
    {
        subscription?.Dispose();
        subscription = null;
    }
}
