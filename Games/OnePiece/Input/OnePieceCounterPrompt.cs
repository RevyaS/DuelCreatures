using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Flow;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;

/// <summary>
/// The counter step, for the player attacked, on the counter screen. ArC takes one card per question and asks again until
/// the player passes, so the picked cards are answered one by one, then the step is passed. A [Counter] event is used at
/// once, since it has a cost and may ask things; the screen then comes back with what was picked. Passed without asking
/// when nothing can counter.
/// </summary>
public sealed class OnePieceCounterPrompt(OnePieceInput input)
{
    // The counter step being answered, what's picked in it, and whether the player is done picking
    OpenWindow? window;
    List<CardBase> picked = [];
    bool confirmed;

    public async Task<Request> Answer(ActionChoice offered, OpenWindow open)
    {
        if(!window.IsSame(open))
        {
            window = open;
            picked = [];
            confirmed = false;
        }
        var counters = offered.OfType<CounterRequest>().ToList();
        if(!confirmed)
        {
            var events = offered.OfType<PlayAbilityRequest>().ToList();
            if(counters.Count == 0 && events.Count == 0) return offered.GetSingle<PassRequest>();

            var battle = open.About as OnePieceBattle ?? throw new InvalidOperationException($"The counter step is about {open.About?.ToString() ?? "nothing"}, not a battle");
            var answer = await input.CounterView.Ask(battle, counters.Select(counter => counter.Card).ToList(), events.Select(play => play.Card).ToList(), picked, input.CardTags);
            picked = [ ..answer.Picked ];
            if(answer.Event is { } played) return events.First(play => play.Card.IsSame(played));
            confirmed = true;
        }

        while(picked.Count > 0)
        {
            var card = picked[0];
            picked.RemoveAt(0);
            if(counters.FirstOrDefault(counter => counter.Card.IsSame(card)) is { } counter) return counter;
        }
        return offered.GetSingle<PassRequest>();
    }
}
