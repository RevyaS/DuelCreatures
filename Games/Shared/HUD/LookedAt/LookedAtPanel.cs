using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Premade;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using DuelCreatures.Data;
using Godot;

/// <summary>
/// Shows that cards were looked at (e.g. the top 3 of a deck), in step with the board, which waits meanwhile. The
/// player's own look turns the cards up one after another (%Cards) and stays until they press OK (%Buttons), which works once
/// all are up. The opponent's shows only how many (%Text), for a moment. Cards revealed show to both: the player's own like their look, the
/// opponent's turn up too, and stay for a moment. Laid out in LookedAtPanel.tscn.
/// </summary>
[Tool]
public partial class LookedAtPanel : Control
{
    /// <summary>The player looked: {0} is how many cards.</summary>
    [Export] public string PlayerText { get; set { field = value; RenderSample(); } } = "You look at {0} card(s)";
    /// <summary>The opponent looked: {0} is how many cards.</summary>
    [Export] public string OpponentText { get; set { field = value; RenderSample(); } } = "Your opponent looked at {0} card(s)";
    /// <summary>The player revealed: {0} is how many cards.</summary>
    [Export] public string PlayerRevealText { get; set; } = "You reveal {0} card(s)";
    /// <summary>The opponent revealed: {0} is how many cards.</summary>
    [Export] public string OpponentRevealText { get; set; } = "Your opponent reveals {0} card(s)";
    /// <summary>Seconds the cards lie face down before the first turns up.</summary>
    [Export] public float BeforeRevealTime { get; set; } = 0.25f;
    /// <summary>Seconds between one card turning up and the next.</summary>
    [Export] public float RevealStagger { get; set; } = 0.12f;
    /// <summary>Seconds it stays shown when nobody has to press OK: what the opponent does, or a bot playing the player's side.</summary>
    [Export] public float HoldTime { get; set; } = 1.5f;
    /// <summary>Seconds more for each face shown then, to read it.</summary>
    [Export] public float HoldTimePerCard { get; set; } = 0.4f;

    /// <summary>Editor only: how many cards were looked at there.</summary>
    [ExportGroup("Editor preview")]
    [Export(PropertyHint.Range, "1, 10, 1")] public int SampleCards { get; set { field = value; RenderSample(); } } = 3;
    /// <summary>Editor only: the opponent looked.</summary>
    [Export] public bool SampleOpponentLooked { get; set { field = value; RenderSample(); } }

    Label text = null!;
    SelectionGrid cards = null!;
    PromptButtons buttons = null!;
    readonly WhileInTree following = new();

    /// <summary>One of the cards shown was tapped.</summary>
    public event Action<CardBase>? CardPressed;

    public override void _Ready()
    {
        text = GetNode<Label>("%Text");
        cards = GetNode<SelectionGrid>("%Cards");
        buttons = GetNode<PromptButtons>("%Buttons");
        RenderSample();
        if(Engine.IsEditorHint()) return;
        cards.CardPressed += item =>
        {
            // A card still face down shows nothing yet
            if(item.CardNode is { IsFront: true }) CardPressed?.Invoke(item.Card);
        };
        Hide();
    }

    private void RenderSample()
    {
        if(!EditorSample.Shows(this)) return;
        // Looked up again: a C# rebuild in the editor resets the fields
        GetNode<Label>("%Text").Text = string.Format(SampleOpponentLooked ? OpponentText : PlayerText, SampleCards);
        var grid = GetNode<SelectionGrid>("%Cards");
        grid.Visible = !SampleOpponentLooked;
        grid.PreviewCards = SampleCards;
        GetNode<Control>("%Buttons").Visible = !SampleOpponentLooked;
    }

    /// <summary>
    /// Shows the looks and reveals of <paramref name="session"/>, in step with the board (through the PresentationContext an
    /// ancestor provides): those <paramref name="showsLook"/> and <paramref name="showsReveal"/> accept. <paramref name="human"/>
    /// is who presses OK: with anyone else playing the player's side (two bots playing), it goes on by itself. Face-down cards have
    /// the sleeve of the zone they're in on <paramref name="driver"/>'s board.
    /// </summary>
    public void Bind(GameSession session, ArcDriver driver, IPlayerInput human, Func<CardsLookedAtEvent, bool> showsLook, Func<RevealRequest, bool> showsReveal)
    {
        var presentation = this.DependOn<PresentationContext>();
        // The player's last look, by the same skill: a card taken from it and then revealed was just shown to them
        LookAtRequest? lastLook = null;
        IDisposable[] subscriptions =
        [
            session.EventBus.Subscribe<LookAtRequest>(look =>
            {
                if(IsPlayers(look)) lastLook = look;
            }),
            session.EventBus.Subscribe<CardsLookedAtEvent>(looked =>
            {
                if(!showsLook(looked)) return;
                if(session.SideOf(looked.Player) == BoardSide.Player) Present(PlayerText, looked.Player, looked.From, looked.Cards);
                else presentation.Present(() => ShowCount(looked.Cards.Count));
            }),
            session.EventBus.Subscribe<RevealRequest>(reveal =>
            {
                if(!showsReveal(reveal)) return;
                if(!IsPlayers(reveal)) Present(OpponentRevealText, reveal.Player, reveal.From, [ reveal.Card ]);
                else if(!JustSeen(reveal)) Present(PlayerRevealText, reveal.Player, reveal.From, [ reveal.Card ]);
            }),
        ];
        following.Follow(this, new Disposable(() =>
        {
            foreach(var subscription in subscriptions) subscription.Dispose();
        }));

        bool IsPlayers(Request request) => session.SideOf(request.Player) == BoardSide.Player;

        bool JustSeen(RevealRequest reveal) => lastLook is { By: Origin.BySkill look } && reveal.By is Origin.BySkill by
            && ReferenceEquals(look.Run, by.Run) && lastLook.Seen.ContainsSame(reveal.Card);

        void Present(string format, PlayerProfile player, ICardSource from, IReadOnlyList<CardBase> shown)
        {
            var confirms = ReferenceEquals(session.InputOf(player), human);
            var sleeve = driver.Shows(from) ? driver.ViewOf(from).Sleeve : null;
            presentation.Present(() => ShowCards(format, shown, presentation, sleeve, confirms));
        }
    }

    private async Task ShowCount(int count)
    {
        Open(OpponentText, count, showsCards: false, confirms: false);
        await this.Wait(HoldTime);
        Hide();
    }

    private async Task ShowCards(string format, IReadOnlyList<CardBase> shown, PresentationContext presentation, SleeveInfo? sleeve, bool confirms)
    {
        Open(format, shown.Count, showsCards: true, confirms);
        var nodes = cards.Show(shown).Select(item => item.CardNode!).ToList();
        foreach(var node in nodes)
        {
            if(sleeve is not null) node.SleeveInfo = sleeve;
            node.IsFront = false;
        }
        try
        {
            await this.Wait(BeforeRevealTime);
            await Task.WhenAll(nodes.Select((node, i) => TurnUp(node, i * RevealStagger, presentation)));
            if(confirms)
            {
                buttons.CanConfirm = true;
                await buttons.NextPress();
            }
            else await this.Wait(HoldTime + HoldTimePerCard * nodes.Count);
        }
        finally
        {
            Hide();
            cards.Clear();
        }
    }

    private void Open(string format, int count, bool showsCards, bool confirms)
    {
        text.Text = string.Format(format, count);
        cards.Visible = showsCards;
        // There from the start, so the panel keeps its size as the cards turn up
        buttons.Visible = confirms;
        buttons.CanConfirm = false;
        Show();
        MoveToFront();
    }

    private async Task TurnUp(Card node, float after, PresentationContext presentation)
    {
        await this.Wait(after);
        await ZonePresentation.Flip(presentation, node, faceUp: true);
    }
}
