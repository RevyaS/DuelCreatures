using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Vanguard;

/// <summary>
/// Guarding the player's attacked units (VanguardAttackPhase.GuardStep), on the guard screen: tap the hand cards, G guardians and
/// interceptors to pick, Guard to answer, No Guard to pass. A guard protects one unit, so when several are attacked the
/// screen asks for each in turn, with the cards the ones before didn't use. ArC says what can be picked together
/// (GuardQuestions): a perfect guard only alone.
/// <para>
/// Nothing moves in the game until Guard. ArC asks again after every guardian until the player passes, so the staged
/// guards are answered one per question, each matched (by card, circle and unit protected) against what it offers, then the window is passed.
/// A staged card that left the hand meanwhile (discarded for a Sentinel) is skipped. A G guardian discards a heal trigger:
/// which one is asked after Guard, when the hand has different ones; a heal picked to guard isn't discarded for it.
/// </para>
/// </summary>
public sealed class VanguardGuardPrompt(VanguardInput input)
{
    public static class Text
    {
        public static string Guard = "Select the cards to guard with";
        /// <summary>When several units are attacked: {0} is the one guarded now, {1} its number, {2} how many there are.</summary>
        public static string GuardOneOf = "Select the cards to guard {0} with ({1} of {2})";
        public static string DiscardHeal = "Discard a heal trigger for the G guardian";
        /// <summary>{0} is how many G guardians were picked, two or more.</summary>
        public static string DiscardHeals = "Discard {0} heal triggers for the G guardians";
    }

    // StillThere: false once what it guards with is gone, e.g. a card discarded for a Sentinel staged before it
    sealed record StagedGuard(Func<bool> StillThere, Func<ActionChoice, Request> Pick);

    // The guard step being answered, and what's left of what the player staged in it
    OpenWindow? window;
    readonly Queue<StagedGuard> staged = new();

    public async Task<Request> Answer(ActionChoice offered, OpenWindow open)
    {
        if(!window.IsSame(open))
        {
            window = open;
            staged.Clear();
            var battle = open.About as VanguardBattle ?? throw new InvalidOperationException($"The guard step is about {open.About?.ToString() ?? "nothing"}, not a battle");
            await Stage(offered, battle);
        }

        while(staged.TryDequeue(out var guard))
        {
            if(guard.StillThere()) return guard.Pick(offered);
        }
        return offered.GetSingle<PassRequest>();
    }

    private async Task Stage(ActionChoice offered, VanguardBattle battle)
    {
        var attacked = battle.TargetSpaces.Where(circle => !circle.IsEmpty).ToList();
        List<CardBase> used = [];
        for(int i = 0; i < attacked.Count; i++)
        {
            var circle = attacked[i];
            var hint = attacked.Count == 1 ? Text.Guard : string.Format(Text.GuardOneOf, circle.Card!.Name, i + 1, attacked.Count);
            var question = offered.ChooseGuardsFor(circle, hint, used);
            if(question.Offered.Count == 0) continue;
            var picks = await input.GuardView.Stage(question, battle.AttackerSpace, circle, input.TagOf);
            var calledG = picks.OfType<VanguardGGuardianCard>().ToList();
            var intercepts = offered.WhereOf<InterceptRequest>(intercept => intercept.Protects.IsSame(circle) && picks.ContainsSame(intercept.RearGuard.Card))
                .Select(intercept => intercept.RearGuard).ToList();
            var called = picks.Where(card => offered.Contains<CallGuardianRequest>(call => call.Protects.IsSame(circle) && call.Guardian.IsSame(card))).ToList();

            if(calledG.Count > 0)
            {
                var gCalls = offered.WhereOf<CallGGuardianRequest>(call => call.Protects.IsSame(circle) && calledG.ContainsSame(call.Guardian)).ToList();
                var heals = gCalls.Select(call => call.Discarded).DistinctBy(card => card, ReferenceEqualityComparer.Instance)
                    .Where(heal => !used.ContainsSame(heal) && !picks.ContainsSame(heal)).ToList();
                var discarded = await ChooseHeals(gCalls[0], heals, calledG.Count);
                foreach(var (guardian, heal) in calledG.Zip(discarded))
                {
                    used.Add(guardian);
                    used.Add(heal);
                    staged.Enqueue(new(() => input.PlayArea.Hand.Cards.ContainsSame(heal) && input.PlayArea.GZone.Cards.ContainsSame(guardian), now => now.GetSingle<CallGGuardianRequest>(
                        call => call.Guardian.IsSame(guardian) && call.Discarded.IsSame(heal) && call.Protects.IsSame(circle))));
                }
            }

            foreach(var rearGuard in intercepts)
            {
                var unit = rearGuard.Card!;
                used.Add(unit);
                staged.Enqueue(new(() => rearGuard.Card.IsSame(unit), now => now.GetSingle<InterceptRequest>(
                    intercept => intercept.RearGuard.IsSame(rearGuard) && intercept.Protects.IsSame(circle))));
            }
            foreach(var card in called)
            {
                used.Add(card);
                staged.Enqueue(new(() => input.PlayArea.Hand.Cards.ContainsSame(card), now => now.GetSingle<CallGuardianRequest>(
                    call => call.Guardian.IsSame(card) && call.Protects.IsSame(circle))));
            }
        }
    }

    // Asked only when it matters: not when all are discarded, or all are copies of one card
    private async Task<IReadOnlyList<CardBase>> ChooseHeals(CallGGuardianRequest purpose, IReadOnlyList<VanguardCard> heals, int count)
    {
        if(heals.Count == count || heals.DistinctBy(heal => heal.CopyKey).Count() == 1) return heals.Take(count).ToList();
        var prompt = count == 1 ? Text.DiscardHeal : string.Format(Text.DiscardHeals, count);
        return await input.Views.CardSelect.ChooseCards(new CardSelectRequest(new(heals, Quantity.Exactly(count), prompt, purpose), prompt, input.TagOf));
    }
}
