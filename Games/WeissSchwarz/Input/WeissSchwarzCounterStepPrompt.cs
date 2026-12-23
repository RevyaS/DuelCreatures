using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.Skills;

/// <summary>
/// The counter step, for the defending player: the backups ([COUNTER] skills, ActivateSkillRequest) and counter events
/// (PlayAbilityRequest) ArC offers, on the swipe-up picker. Swipe one up to use it, tap it for its details; Cancel passes.
/// </summary>
public sealed class WeissSchwarzCounterStepPrompt(WeissSchwarzInput input, ActionChoice offered)
{
    public static class Text
    {
        public static string Counter = "Counter Step: swipe a backup or counter event up to use it, or Cancel to pass";
    }

    public async Task<Request> Answer()
    {
        List<SwipeUpOption<Request>> options =
        [
            .. offered.OfType<ActivateSkillRequest>().Select(use => new SwipeUpOption<Request>(use.Card, use)),
            .. offered.OfType<PlayAbilityRequest>().Select(play => new SwipeUpOption<Request>(play.Card, play)),
        ];
        if(options.Count == 0) return offered.GetSingle<PassRequest>();

        var (picked, request) = await input.Screens.SwipeUp.PickOne(Text.Counter, options, canCancel: true, shown => input.ShowDetails(DetailOf(shown)));
        return picked ? request : offered.GetSingle<PassRequest>();
    }

    private static CardDetail DetailOf(Request request) => request switch
    {
        ActivateSkillRequest use => CardDetail.FocusedOn(use),
        PlayAbilityRequest play => new CardDetail(play.Card),
        _ => throw new System.NotSupportedException($"No details for {request.GetType().Name}"),
    };
}
