using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;
using Godot;

// The Vanguard board (see BoardView): %Player1Area and %Player2Area are VanguardPlayAreaView scenes holding one zone
// node per VanguardPlayArea zone, %GuardZone (the guardian circle) is shared. Its components (zone extensions like
// GuardianShields, and session components like the phase label and VanguardBattleLines) find the session, the board's
// presentation and the driver through it.
public partial class VanguardBoardView : BoardView<VanguardGameSession, VanguardPlayArea>, IProvide<VanguardGameSession>
{
    VanguardGameSession IProvide<VanguardGameSession>.Value() => Session;

    VanguardPlayAreaView Player1Area = null!;

    /// <summary>The player's play area scene (e.g. where the input hint is: under its phase label).</summary>
    public VanguardPlayAreaView PlayerArea => Player1Area;

    public override void _Ready()
    {
        base._Ready();
        Player1Area = GetNode<VanguardPlayAreaView>($"%{nameof(Player1Area)}");
    }

    protected override GamePresentation Presentation { get; } = new VanguardPresentation();

    protected override TwoPlayerBoard<VanguardPlayArea> BoardOf(VanguardGameSession session) => session.Game.Board;

    // The soul is under the vanguard: nothing shows it on the board (it's listed from the vanguard)
    protected override ICardSpace[] HiddenZones(VanguardPlayArea area) => [ area.Soul ];

    protected override void Configure(ArcDriver driver, VanguardGameSession session)
    {
        // The phase and turn labels, the battle lines
        driver.BindAll<GameSession>(this, session);
        // Each player's status bar, at their edge of the screen
        var (player, opponent) = AreasOf(session);
        GetNode<VanguardStatusBar>("%PlayerStatus").Bind(player);
        GetNode<VanguardStatusBar>("%OpponentStatus").Bind(opponent);
    }
}
