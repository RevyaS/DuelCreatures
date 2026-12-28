using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;

/// <summary>
/// The Stride Step, after the ride: the G units an offered stride (PlayUnitRequest with VanguardStride) has, on the swipe-up
/// picker, copies of a card as one. Swiping one up strides it, and its cost is asked next; Cancel doesn't stride.
/// </summary>
public sealed class VanguardStrideStepStrategy(VanguardInput input, ActionChoice offered)
{
    public static class Text
    {
        public static string Stride = "Select a G unit to Stride";
    }

    public async Task<Request> Answer()
    {
        var strides = offered.WhereOf<PlayUnitRequest>(play => play.Mechanic is VanguardStride)
            .DistinctBy(stride => stride.Card.CopyKey)
            .Select(stride => new SwipeUpOption<PlayUnitRequest>(stride.Card, stride))
            .ToList();
        var (picked, stride) = await input.Views.SwipeUp.PickOne(Text.Stride, strides, canCancel: true,
            shown => input.ShowDetails(new CardDetail(shown.Card, input.PlayArea.GZone, [])));
        return picked ? stride : offered.GetSingle<EndPhaseRequest>();
    }
}
