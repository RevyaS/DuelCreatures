using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;
using ArC.CardGames.Premade;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// Whether a card goes on the top of the deck or somewhere else (Knight of Blood, Justia: or the waiting room): a button for
/// each, on the card prompt screen with the card whose skill asks. Other "choose one of" questions stay on the swipe-up picker:
/// their options are whole effects, too long for a button.
/// </summary>
public sealed class WeissSchwarzTopOfDeckStrategy(CardPromptView screen) : QuestionStrategy<SkillOption>
{
    readonly TwoOptionsQuestionStrategy buttons = new(screen);

    public override bool Handles(Choosing<SkillOption> question)
        => buttons.Handles(question) && question.Offered.Any(option => option.Label == WeissSchwarzCardFactory.BrownDust2.JustiaToTopOfDeckLabel);

    public override Task<IReadOnlyList<SkillOption>> Answer(Choosing<SkillOption> question) => buttons.Answer(question);
}
