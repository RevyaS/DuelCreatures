using System;
using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.YuGiOh;

// The YuGiOh board (see BoardView): %Player1Area and %Player2Area hold one zone node per YuGiOhPlayArea zone,
// %ExtraMonsterZone1/2 are shared. The life points in each play area scene are bound to their play area by the driver.
// Activations and Xyz Summons are played by YuGiOhActivations, as YuGiOhPresentation says.
public partial class YuGiOhBoardView : BoardView<YuGiOhGameSession, YuGiOhPlayArea>
{
    readonly YuGiOhPresentation look = new();
    YuGiOhActivations? activations;
    YuGiOhChainLinks? chain;

    /// <summary>The chain as the board shows it now (<see cref="YuGiOhChainLinks"/>).</summary>
    public IReadOnlyList<ShownChainLink> ShownChain => chain?.Shown ?? throw new InvalidOperationException($"{Name} has no game shown yet ({nameof(Show)})");

    protected override GamePresentation Presentation => look;

    protected override TwoPlayerBoard<YuGiOhPlayArea> BoardOf(YuGiOhGameSession session) => session.Game.Board;

    protected override void Configure(ArcDriver driver, YuGiOhGameSession session)
    {
        // Before the activations: a card has its number while it rises
        chain = new YuGiOhChainLinks(session, driver);
        activations = new YuGiOhActivations(session, driver, look);
    }

    public override void _ExitTree()
    {
        activations?.Dispose();
        chain?.Dispose();
        base._ExitTree();
    }
}
