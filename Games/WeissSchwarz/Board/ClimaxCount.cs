using System.Linq;
using ArC.CardGames.WeissSchwarz;
using Godot;

/// <summary>
/// How many climax cards are in the waiting room. Put it in the waiting room's pile: it follows what the pile shows, in
/// step with the board.
/// </summary>
[GlobalClass]
public partial class ClimaxCount : Label, IBindable<WaitingRoom>
{
    /// <summary>What it says; {0} is the number of climax cards.</summary>
    [Export] public string Format { get; set; } = "CX {0}";

    // The pile goes with it, so there is nothing to unsubscribe
    public override void _Ready() => GetParent<StackZone>().Presented += Show;

    public void Bind(WaitingRoom waitingRoom) => Show(ZoneSnapshot.Of(waitingRoom));

    private void Show(ZoneSnapshot pile) => Text = string.Format(Format, pile.Cards.Count(card => card.Card is WeissSchwarzClimaxCard));
}
