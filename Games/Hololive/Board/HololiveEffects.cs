using System.Threading.Tasks;
using ArC.CardGames.Components;
using Godot;

/// <summary>
/// How Hololive's own animations look, with <see cref="HololivePresentation"/>'s timings. It only plays them on the cards
/// it's given; <see cref="CheerAttachments"/> says when, from the game's events, and the animation sandbox plays them
/// without a game.
/// </summary>
public sealed class HololiveEffects(HololivePresentation look, Presenter presenter)
{
    /// <summary>
    /// <paramref name="cheer"/> goes from <paramref name="from"/> (global) to just below <paramref name="member"/>'s card in
    /// <paramref name="view"/>, face up; if the card lies sideways it turns like it there; then it slides in under the card.
    /// "Below" is the card's own bottom edge, so it's at the side of a rested card, and above an opponent's.
    /// </summary>
    public async Task AttachCheer(CardBase cheer, Transform2D from, CardBase member, IZoneView view, PresentationContext context)
    {
        if(!Presenter.Animates(context.Side) || presenter.Flights is not { } flights) return;

        // Read again every frame: the card may still be moving (a back stage making room)
        Transform2D Member() => view.FindCardNode(member)?.GetGlobalTransform() ?? view.GetCardTransform(member);
        Transform2D Below() => CardFlightLayer.Below(Member(), look.CheerGap);
        // How far the card is turned from standing in its zone (the far side's whole play area is turned half a turn)
        var turnedBy = Mathf.AngleDifference(((Control)view).GetGlobalTransform().Rotation, Member().Rotation);
        var standing = new CardPose(RotationDeg: -Mathf.RadToDeg(turnedBy));

        using var standIn = new StandIn(flights, cheer, from, true, null);
        await flights.Travel(standIn.Copy, from, () => CardFlightLayer.Posed(Below(), standing), look.CheerToMember);
        if(Mathf.Abs(turnedBy) > 0.01f)
        {
            await flights.PlayPoses(standIn.Copy, Below, new(look.CheerTurn, standing, CardPose.Rest with { At = 1 }));
        }
        await flights.Wait(look.CheerHold);
        await flights.SlideUnder(standIn.Copy, Member, look.CheerGap, look.CheerInsert);
    }
}
