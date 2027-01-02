using System.Collections.Generic;
using System.Linq;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using Godot;

// The Vanguard board (see BoardView): %Player1Area and %Player2Area are VanguardPlayAreaView scenes holding one zone
// node per VanguardPlayArea zone, %GuardZone (the guardian circle) is shared. Its components (zone extensions like
// GuardianShields, and session components like the phase banner and VanguardBattleLines) find the session, the board's
// presentation and the driver through it.
public partial class VanguardBoardView : BoardView<VanguardGameSession, VanguardPlayArea>, IProvide<VanguardGameSession>
{
    LegionMates? legionMates;
    ImaginaryGifts? gifts;

    VanguardGameSession IProvide<VanguardGameSession>.Value() => Session;

    /// <summary>The powers of the battle being fought, which the guard and trigger screens preview on.</summary>
    public BattlePowers Powers => GetNode<BattlePowers>($"%Battle{nameof(Powers)}");
    /// <summary>The arrows of the battle being fought, which the guard screen has fly over and over.</summary>
    public VanguardBattleLines Lines => GetNode<VanguardBattleLines>($"%Battle{nameof(Lines)}");
    /// <summary>The units perfect guards protect in the battle being fought.</summary>
    public PerfectGuards PerfectGuards => GetNode<PerfectGuards>($"%{nameof(PerfectGuards)}");

    /// <summary>The space left between the two fields while they're together (<see cref="BringFieldsTogether"/>), in the board's own size.</summary>
    [Export] public float FieldGap { get; set; } = 12;

    // What lies between the fields or over their edges (the guardian circle, the phase, the hands...): in this group in the scene
    static readonly StringName AroundTheFields = "around_the_fields";

    // While the fields are together: where the opponent's was, and what was hidden
    (Vector2 OpponentPlace, List<CanvasItem> Hidden)? together;

    /// <summary>
    /// Moves the opponent's field up to the player's, with nothing between or over them, to show only the two fields; or puts everything
    /// back. Nothing may be moving on the board meanwhile.
    /// </summary>
    public void BringFieldsTogether(bool on)
    {
        if(on == together is not null) return;
        var (own, opponent) = (GetNode<Control>("%Player1Area"), GetNode<Control>("%Player2Area"));
        if(on)
        {
            var hidden = GetTree().GetNodesInGroup(AroundTheFields).OfType<CanvasItem>().Where(item => IsAncestorOf(item) && item.Visible).ToList();
            together = (opponent.Position, hidden);
            foreach(var item in hidden) item.Hide();
            opponent.Position += new Vector2(0, BoundsOf(own).Position.Y - BoundsOf(opponent).End.Y - FieldGap);
        }
        else if(together is { } before)
        {
            together = null;
            opponent.Position = before.OpponentPlace;
            foreach(var item in before.Hidden) item.Show();
        }
        Powers.FollowCircles();
        Lines.FollowCircles();
        PerfectGuards.FollowCircles();
    }

    private Rect2 BoundsOf(Control area) => GetGlobalTransform().AffineInverse() * area.GetGlobalTransform() * new Rect2(Vector2.Zero, area.Size);

    protected override GamePresentation Presentation { get; } = new VanguardPresentation();

    protected override TwoPlayerBoard<VanguardPlayArea> BoardOf(VanguardGameSession session) => session.Game.Board;

    // The soul is under the vanguard: nothing shows it on the board (it's listed from the vanguard and the status bar).
    // The gift markers show on or as their circles (ImaginaryGifts)
    protected override ICardSpace[] HiddenZones(VanguardPlayArea area) => [ area.Soul, area.Gifts ];

    protected override void Configure(ArcDriver driver, VanguardGameSession session)
    {
        // The phase, the battle lines
        driver.BindAll(this, session);
        // Each player's status bar, at their edge of the screen
        var (player, opponent) = AreasOf(session);
        GetNode<VanguardStatusBar>("%PlayerStatus").Bind(player);
        GetNode<VanguardStatusBar>("%OpponentStatus").Bind(opponent);
        legionMates = new(session, driver);
        gifts = new(session, driver);
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        legionMates?.Dispose();
        gifts?.Dispose();
    }
}
