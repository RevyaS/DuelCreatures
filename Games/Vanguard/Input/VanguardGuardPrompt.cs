using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Vanguard;

/// <summary>
/// Guarding the player's attacked units (VanguardAttackPhase.GuardStep), on the guard screen: tap the hand cards and
/// interceptors to pick, Guard to answer, No Guard to pass. A guard protects one unit, so when several are attacked the
/// screen asks for each in turn, with the cards the ones before didn't use.
/// <para>
/// Nothing moves in the game until Guard. ArC asks again after every guardian until the player passes, so the staged
/// guards are answered one per question, each matched (by card, circle and unit protected) against what it offers, then the window is passed.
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

    // The guard step being answered, and what's left of what the player staged in it
    OpenWindow? window;
    readonly Queue<Func<Offered, Request>> staged = new();

    VanguardPlayArea PlayArea => input.PlayArea;

    public async Task<Request> Answer(Offered offered, OpenWindow open)
    {
        if(!ReferenceEquals(window, open))
        {
            window = open;
            staged.Clear();
            var battle = open.About as VanguardBattle ?? throw new InvalidOperationException($"The guard step is about {open.About?.ToString() ?? "nothing"}, not a battle");
            await Stage(offered, battle);
        }

        return staged.TryDequeue(out var guard) ? guard(offered) : offered.Pass;
    }

    private async Task Stage(Offered offered, VanguardBattle battle)
    {
        var attacked = battle.TargetSpaces.Where(circle => !circle.IsEmpty).ToList();
        var used = new HashSet<object>(ReferenceEqualityComparer.Instance);
        for(int i = 0; i < attacked.Count; i++)
        {
            var circle = attacked[i];
            var guardians = offered.Of<CallGuardianRequest>().Where(call => ReferenceEquals(call.Protects, circle) && !used.Contains(call.Guardian))
                .Select(call => call.Guardian).ToList();
            var interceptors = offered.Of<InterceptRequest>().Where(intercept => ReferenceEquals(intercept.Protects, circle) && !used.Contains(intercept.RearGuard))
                .Select(intercept => intercept.RearGuard).ToList();
            if(guardians.Count == 0 && interceptors.Count == 0) continue;
            var hint = attacked.Count == 1 ? Text.Guard : string.Format(Text.GuardOneOf, circle.Card!.Name, i + 1, attacked.Count);
            var (picked, intercepts) = await input.GuardScreen.Stage(hint, battle.AttackerSpace, circle, PlayArea, guardians, interceptors, input.CardTags);

            foreach(var rearGuard in intercepts)
            {
                used.Add(rearGuard);
                staged.Enqueue(now => now.One<InterceptRequest>(
                    intercept => ReferenceEquals(intercept.RearGuard, rearGuard) && ReferenceEquals(intercept.Protects, circle), $"Intercepting with {rearGuard}"));
            }
            foreach(var card in picked)
            {
                used.Add(card);
                staged.Enqueue(now => now.One<CallGuardianRequest>(
                    call => ReferenceEquals(call.Guardian, card) && ReferenceEquals(call.Protects, circle), $"Guarding with {card.Name}"));
            }
        }
    }
}
