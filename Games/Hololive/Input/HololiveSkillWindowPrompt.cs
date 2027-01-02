using System;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Hololive;
using ArC.CardGames.Premade;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;

/// <summary>
/// The moments only skills made for them can be used in (<paramref name="open"/>: a die about to roll, damage about to be
/// dealt...): the skills ArC offers, on the swipe-up picker. Swipe one up to use it, tap it for its details; Cancel passes.
/// </summary>
public sealed class HololiveSkillWindowPrompt(HololiveInput input, ActionChoice offered, OpenWindow open)
{
    public static class Text
    {
        public static string BeforeRoll = "A die is about to roll. Use a skill?";
        public static string AfterDice = "You rolled {0}. Use a skill?";
        /// <summary>{0}: the member about to take it, {1}: how much.</summary>
        public static string BeforeDamage = "{0} is about to take {1} damage. Use a skill?";
        /// <summary>{0}: the member.</summary>
        public static string WhenDowned = "{0} was downed. Use a skill?";
    }

    public async Task<Request> Answer()
    {
        var skills = offered.OfType<ActivateSkillRequest>().Select(use => new SwipeUpOption<ActivateSkillRequest>(use.Card, use)).ToList();
        if(skills.Count == 0) return offered.GetSingle<PassRequest>();

        var (picked, skill) = await input.Views.SwipeUp.PickOne(Title, skills, canCancel: true, shown => input.ShowDetails(CardDetail.FocusedOn(shown)));
        return picked ? skill : offered.GetSingle<PassRequest>();
    }

    private string Title => open.About switch
    {
        RollDieRequest => Text.BeforeRoll,
        DiceRolledEvent rolled => string.Format(Text.AfterDice, string.Join(", ", rolled.Results)),
        DealDamageRequest damage => string.Format(Text.BeforeDamage, damage.Target.Card.Name, damage.Amount),
        HolomemDownedEvent downed => string.Format(Text.WhenDowned, downed.Member.Name),
        _ => throw new NotSupportedException($"{nameof(HololiveSkillWindowPrompt)} has no title for {open}"),
    };
}
