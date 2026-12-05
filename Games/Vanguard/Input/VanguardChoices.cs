using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Setup;
using ArC.CardGames.Vanguard;
using SkillOption = ArC.CardGames.Skills.SkillOption;
using ActivateSkillRequest = ArC.CardGames.Skills.ActivateSkillRequest;

/// <summary>
/// Vanguard's own picks (VanguardInputProvider answers the rest with the shared prompts): the mulligan by its purpose; a
/// trigger's unit on the trigger screen; circles, and units by their circles, on the enlarged field (FieldSelectScreen:
/// several are numbered, then OK); any other cards on the card selection screen (CardSelectScreen, through an
/// ICardSelectionStrategy per kind of pick: counter blast, counter charge, heal, any other).
/// </summary>
public sealed class VanguardChoices(VanguardInput input) : GameChoices
{
    /// <summary>The prompts' wording, in one place.</summary>
    public static class Text
    {
        public static string Select(int minimum, int maximum) => minimum == maximum ? $"Select {maximum}" : $"Select {minimum}-{maximum}";
        public static string ProvidePower = "Tap a unit to give the trigger's power";
        public static string ProvideCritical = "Tap a unit to give the trigger's critical";
        public static string Stand = "Tap a resting rear-guard to stand it";
        public static string Heal = "Select Card to Heal";
        public static string CounterBlast(int amount) => $"Counter Blast {amount}: select the damage to turn face down";
        public static string CounterCharge(int amount) => $"Counter Charge {amount}: select the damage to turn face up";
    }

    VanguardPlayArea PlayArea => input.PlayArea;
    readonly VanguardMulliganStrategy mulligan = new(input);

    // The card selection screen's kinds of picks, the most specific first; the default takes any other
    readonly IReadOnlyList<ICardSelectionStrategy> cardSelections =
    [
        new CounterBlastSelection(input),
        new CounterChargeSelection(input),
        new HealSelection(input),
        new DefaultCardSelection(input),
    ];

    #region Choose
    /// <summary>
    /// Vanguard's own questions: the mulligan, a trigger's unit (on the trigger screen) and circles with Vanguard's hint;
    /// null for any other, which the shared prompts answer.
    /// </summary>
    public override async Task<IReadOnlyList<T>?> TryChoose<T>(Choosing<T> question)
    {
        if(question.Purpose is MulliganQuestion.Return && question is Choosing<CardBase> redraw)
        {
            return (IReadOnlyList<T>)await mulligan.Choose(redraw);
        }
        if(question.Purpose is TriggerQuestion.Power or TriggerQuestion.Critical or TriggerQuestion.Stand && typeof(ICardSpace).IsAssignableFrom(typeof(T)))
        {
            IReadOnlyList<T> target = [ (T)await ChooseTriggerTarget((TriggerQuestion)question.Purpose, question.Offered.Cast<ICardSpace>().ToList()) ];
            return target;
        }
        if(typeof(ICardSpace).IsAssignableFrom(typeof(T)))
        {
            return (await ChooseZones(question.Offered.Cast<ICardSpace>().ToList(), question.Minimum, question.Maximum, ZoneHint(question.Purpose, question.Prompt), question.CanCancel)).Cast<T>().ToList();
        }
        return null;
    }
    private static string ZoneHint(IQuestionPurpose purpose, string prompt) => purpose switch
    {
        TriggerQuestion.Power => Text.ProvidePower,
        TriggerQuestion.Critical => Text.ProvideCritical,
        TriggerQuestion.Stand => Text.Stand,
        _ => prompt,
    };

    // A trigger's unit: on the trigger screen, the board as it is with the attack drawn, the prompt between both sides
    private Task<ICardSpace> ChooseTriggerTarget(TriggerQuestion purpose, List<ICardSpace> candidates)
        => input.TriggerSelect.ChooseTriggerTarget(purpose, candidates, ZoneHint(purpose, ""));

    // On the enlarged field (FieldSelectScreen): one, tap it; several, tap to number them, tap again to drop, then OK
    private async Task<List<ICardSpace>> ChooseZones(List<ICardSpace> candidates, int minimum, int maximum, string hint, bool canCancel)
        => (await input.Screens.FieldSelect.ChooseZones(candidates, minimum, maximum, hint, canCancel)).ToList();

    // Units only: on the enlarged field. Anything else (the hand, the soul, the drop zone, the deck, the damage zone, or
    // several places at once): the card selection screen, by the first selection strategy that handles the question
    public override async Task<IReadOnlyList<CardBase>?> ChooseCards(Choosing<CardBase> question)
    {
        if(question.Offered.Count == 0) return [];

        var circles = question.Offered.Select(CircleOf).ToList();
        if(circles.All(circle => circle is not null))
        {
            var chosen = await ChooseZones(circles.Cast<ICardSpace>().ToList(), question.Minimum, question.Maximum, question.Prompt, question.CanCancel);
            return chosen.Select(zone => ((UnitCircle)zone).Card!).Cast<CardBase>().ToList();
        }
        return await cardSelections.First(selection => selection.Handles(question)).Choose(question);
    }

    private UnitCircle? CircleOf(CardBase card)
        => new[] { PlayArea, input.OpponentPlayArea }
            .SelectMany(area => area.Rearguards.Cast<UnitCircle>().Prepend(area.Vanguard))
            .FirstOrDefault(circle => ReferenceEquals(circle.Card, card));

    #endregion
}
