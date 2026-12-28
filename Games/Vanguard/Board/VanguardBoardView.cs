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
