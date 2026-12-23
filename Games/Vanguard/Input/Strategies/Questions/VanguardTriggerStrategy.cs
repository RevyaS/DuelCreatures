using System.Collections.Generic;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;

/// <summary>The unit a trigger gives its power, critical or stand to: tapped on the trigger screen, the battle on top.</summary>
public sealed class VanguardTriggerStrategy(VanguardTriggerSelectScreen screen) : QuestionStrategy<ICardSpace>
{
    public static class Text
    {
        public static string Power = "Tap a unit to give the trigger's power";
        public static string Critical = "Tap a unit to give the trigger's critical";
        public static string Stand = "Tap a resting rear-guard to stand it";
    }

    public override bool Handles(Choosing<ICardSpace> question) => HintFor(question.Purpose) is not null;

    public override async Task<IReadOnlyList<ICardSpace>> Answer(Choosing<ICardSpace> question)
        => [ await screen.ChooseTriggerTarget(question, HintFor(question.Purpose)!) ];

    private static string? HintFor(IQuestionPurpose purpose) => purpose switch
    {
        TriggerQuestion.Power => Text.Power,
        TriggerQuestion.Critical => Text.Critical,
        TriggerQuestion.Stand => Text.Stand,
        _ => null,
    };
}
