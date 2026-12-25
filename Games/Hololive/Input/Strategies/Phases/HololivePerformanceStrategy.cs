using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;

/// <summary>
/// The performance step by touch, for the turn player: tap the center or the collab and press an art in the bubble pointing
/// at it, or in its details (each performance is one art, so the art is what declares the attack). Only the arts an offered performance
/// uses can be pressed. An art that can reach one member is performed on it; one that can reach several asks which on
/// the field selection screen (cancelling comes back here). Next Phase ends it.
/// </summary>
public sealed class HololivePerformanceStrategy(HololiveInput input, ActionChoice offered)
{
    public static class Text
    {
        public static string Perform = "Performance: tap your center or collab and pick an art";
        public static string TargetWhich = "Pick the member to perform on";
    }

    public async Task<Request> Answer()
    {
        // A pick cancelled on the field selection screen comes back here
        while(true)
        {
            if(await Next() is { } request) return request;
        }
    }

    private async Task<Request?> Next()
    {
        var performers = offered.OfType<AttackRequest<HololiveArt>>()
            .Select(performance => input.PlayArea.FieldSpaceOf<PerformerPosition>(performance.Attacker))
            .OfType<PerformerPosition>()
            .Distinct(ReferenceEqualityComparer.Instance).Cast<ICardSpace>().ToList();
        IGesture gesture;
        using(var scope = input.Board.Scope()
            .Activatable((card, _, skill) => skill is HololiveArt art && Performances(card, art).Any())
            .Button(BoardButton.NextPhase)
            .Hint(Text.Perform)
            // The members that can still perform float; one that performed is set down
            .Lift(performers))
        {
            foreach(var performer in performers) scope.Cards(performer);
            // A tap opens the bubble, or moves it to the other performer
            while((gesture = await scope.Next()) is CardClicked tapped) input.ShowBubble(tapped.Card, tapped.Zone);
            input.HideBubble();
        }

        switch(gesture)
        {
            case ButtonPressed:
                return offered.GetSingle<EndPhaseRequest>();
            case SkillActivated { Card: var card, Skill: HololiveArt art }:
                return await OnTarget(Performances(card, art).ToList());
            case var other:
                throw new InvalidOperationException($"{nameof(HololivePerformanceStrategy)} allowed {other} but doesn't handle it");
        }
    }

    private IEnumerable<AttackRequest<HololiveArt>> Performances(CardBase card, HololiveArt art)
        => offered.WhereOf<AttackRequest<HololiveArt>>(performance => performance.Way.IsSame(art) && performance.Attacker.Card.IsSame(card));

    // The performance on the one member it can reach; for several, the member tapped on the field selection screen
    private async Task<Request?> OnTarget(IReadOnlyList<AttackRequest<HololiveArt>> performances)
    {
        var targets = performances.SelectMany(performance => performance.UnitTargets)
            .Select(target => target.Card).Distinct(ReferenceEqualityComparer.Instance).Cast<CardBase>().ToList();
        if(performances.Count == 1 && targets.Count <= 1) return performances[0];
        var picked = await input.Views.FieldSelect.PickCardsOnField(
            new Choosing<CardBase>(targets, Quantity.Exactly(1), Text.TargetWhich, performances[0], CanCancel: true));
        if(picked.Count == 0) return null;
        return performances.First(performance => performance.UnitTargets.Any(target => target.Card.IsSame(picked[0])));
    }
}
