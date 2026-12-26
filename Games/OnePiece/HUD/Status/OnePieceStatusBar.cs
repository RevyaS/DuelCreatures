using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using Godot;

/// <summary>
/// A player's status in one line: how many cards are in life, the hand, the deck and the trash, and how many DON!! can still
/// be used of all those out of the DON!! deck (also those given to a card). Pressing the trash's count is pressing the trash
/// on the board. Kept current with the board once it follows a play area.
/// </summary>
[Tool]
public partial class OnePieceStatusBar : Control
{
    readonly record struct Status(int Life, int Hand, int ActiveDons, int AllDons, int Deck, int Trash)
    {
        public static Status Of(OnePiecePlayArea area) => new(area.Life.Count, area.Hand.Count, area.DonArea.VerticalCardCount,
            area.DonArea.Count + area.UnitsInPlay.Sum(unit => unit.Attached(OnePieceAttachments.Dons).Count), area.Deck.Count, area.Trash.Count);
    }

    /// <summary>The opponent's bar: in <see cref="OpponentBox"/>.</summary>
    [Export] public bool Opponent { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the player's bar.</summary>
    [Export] public StyleBox? PlayerBox { get; set { field = value; Render(); } }
    /// <summary>Behind each part of the opponent's bar.</summary>
    [Export] public StyleBox? OpponentBox { get; set { field = value; Render(); } }

    /// <summary>{0}: the DON!! that can still be used; {1}: all those out of the DON!! deck.</summary>
    [Export] public string DonFormat { get; set; } = "DON!! {0}/{1}";
    /// <summary>{0}: the number of cards.</summary>
    [Export] public string TrashFormat { get; set; } = "TRASH {0}";

    readonly WhileInTree following = new();

    public override void _Ready() => Render();

    /// <summary>Shows <paramref name="area"/>, whose trash is on the board <paramref name="driver"/> shows.</summary>
    public void Follow(OnePiecePlayArea area, ArcDriver driver)
    {
        GetNode<Button>("%Trash").Presses(area.Trash, driver);
        Show(Status.Of(area));
        following.Follow(this, SettledReading.Of(area.EventBus, this.DependOn<PresentationContext>(), () => Status.Of(area), Show));
    }

    private void Show(Status status)
    {
        GetNode<CountingLabel>("%Life").CountTo(status.Life);
        GetNode<CountingLabel>("%Hand").CountTo(status.Hand);
        GetNode<Label>("%Don").Text = string.Format(DonFormat, status.ActiveDons, status.AllDons);
        GetNode<CountingLabel>("%Deck").CountTo(status.Deck);
        GetNode<Button>("%Trash").Text = string.Format(TrashFormat, status.Trash);
    }

    private void Render()
    {
        if(!IsNodeReady()) return;
        if((Opponent ? OpponentBox : PlayerBox) is { } box) StatusBarParts.Dress(GetNode("%Parts"), box);
    }
}
