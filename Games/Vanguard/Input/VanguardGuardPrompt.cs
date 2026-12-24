using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Vanguard;

/// <summary>
/// Guarding the player's attacked units (VanguardAttackPhase.GuardStep), on the guard screen: tap the hand cards and
/// interceptors to pick, Guard to answer, No Guard to pass. A guard protects one unit, so when several are attacked the
/// screen asks for each in turn, with the cards the ones before didn't use.
/// <para>
/// Nothing moves in the game until Guard. ArC asks again after every guardian until the player passes, so the staged
/// guards are answered one per question, each matched (by card, circle and unit protected) against what it offers, then the window is passed.
/// A staged card that left the hand meanwhile (discarded for a Sentinel) is skipped.
/// </para>
/// </summary>
public sealed class VanguardGuardPrompt(VanguardInput input)
{
    public static class Text
    {
        public static string Guard = "Select the cards to guard with";
        /// <summary>When several units are attacked: {0} is the one guarded now, {1} its number, {2} how many there are.</summary>
        public static string GuardOneOf = "Select the cards to guard {0} with ({1} of {2})";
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
        var used = new HashSet<object>(ReferenceEqualityComparer.Instance);
        for(int i = 0; i < attacked.Count; i++)
        {
            var circle = attacked[i];
            var guardians = offered.WhereOf<CallGuardianRequest>(call => call.Protects.IsSame(circle) && !used.Contains(call.Guardian))
                .Select(call => call.Guardian).ToList();
            var interceptors = offered.WhereOf<InterceptRequest>(intercept => intercept.Protects.IsSame(circle) && !used.Contains(intercept.RearGuard))
                .Select(intercept => intercept.RearGuard).ToList();
            if(guardians.Count == 0 && interceptors.Count == 0) continue;
            var hint = attacked.Count == 1 ? Text.Guard : string.Format(Text.GuardOneOf, circle.Card!.Name, i + 1, attacked.Count);
            var (picked, intercepts) = await input.GuardView.Stage(hint, battle.AttackerSpace, circle, guardians, interceptors, input.CardTags);

            foreach(var rearGuard in intercepts)
            {
                used.Add(rearGuard);
                var unit = rearGuard.Card;
                staged.Enqueue(new(() => rearGuard.Card.IsSame(unit), now => now.GetSingle<InterceptRequest>(
                    intercept => intercept.RearGuard.IsSame(rearGuard) && intercept.Protects.IsSame(circle))));
            }
            foreach(var card in picked)
            {
                used.Add(card);
                staged.Enqueue(new(() => input.PlayArea.Hand.Cards.ContainsSame(card), now => now.GetSingle<CallGuardianRequest>(
                    call => call.Guardian.IsSame(card) && call.Protects.IsSame(circle))));
            }
        }
    }
}
