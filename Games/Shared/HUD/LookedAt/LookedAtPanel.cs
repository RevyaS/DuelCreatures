using System;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Rules;
using Godot;

/// <summary>
/// Shows that cards were looked at (e.g. the top 3 of a deck), in step with the board, which waits meanwhile: the
/// player's own look shows their faces (%Cards), the opponent's only how many (%Text). Laid out in LookedAtPanel.tscn.
/// </summary>
[Tool]
public partial class LookedAtPanel : Control
{
    /// <summary>The player looked: {0} is how many cards.</summary>
    [Export] public string PlayerText { get; set { field = value; RenderSample(); } } = "You look at {0} card(s)";
    /// <summary>The opponent looked: {0} is how many cards.</summary>
    [Export] public string OpponentText { get; set { field = value; RenderSample(); } } = "Your opponent looked at {0} card(s)";
    /// <summary>Seconds it stays shown.</summary>
    [Export] public float HoldTime { get; set; } = 1.5f;
    /// <summary>Seconds more for each face shown, to read it.</summary>
    [Export] public float HoldTimePerCard { get; set; } = 0.4f;

    /// <summary>Editor only: how many cards were looked at there.</summary>
    [ExportGroup("Editor preview")]
    [Export(PropertyHint.Range, "1, 10, 1")] public int SampleCards { get; set { field = value; RenderSample(); } } = 3;
    /// <summary>Editor only: the opponent looked.</summary>
    [Export] public bool SampleOpponentLooked { get; set { field = value; RenderSample(); } }

    Label text = null!;
    SelectionGrid cards = null!;
    readonly WhileInTree following = new();

    public override void _Ready()
    {
        text = GetNode<Label>("%Text");
        cards = GetNode<SelectionGrid>("%Cards");
        RenderSample();
        if(!Engine.IsEditorHint()) Hide();
    }

    private void RenderSample()
    {
        if(!EditorSample.Shows(this)) return;
        // Looked up again: a C# rebuild in the editor resets the fields
        GetNode<Label>("%Text").Text = string.Format(SampleOpponentLooked ? OpponentText : PlayerText, SampleCards);
        var grid = GetNode<SelectionGrid>("%Cards");
        grid.Visible = !SampleOpponentLooked;
        grid.PreviewCards = SampleCards;
    }

    /// <summary>Shows the looks of <paramref name="session"/>, in step with the board (through the PresentationContext an ancestor provides): those <paramref name="shows"/> accepts.</summary>
    public void Bind(GameSession session, Func<CardsLookedAtEvent, bool> shows)
    {
        var presentation = this.DependOn<PresentationContext>();
        following.Follow(this, session.EventBus.Subscribe<CardsLookedAtEvent>(looked =>
        {
            if(!shows(looked)) return;
            var mine = session.SideOf(looked.Player) == BoardSide.Player;
            presentation.Present(() => ShowLook(looked, mine));
        }));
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
}
