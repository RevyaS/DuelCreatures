using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;

/// <summary>
/// The main phase by touch, for the turn player:
/// <list type="bullet">
/// <item>drag a Character from the hand onto your Characters, a Stage onto its place, an event out onto the board's
/// SkillActivationArea: <b>Play</b> (a Character onto a full row asks which one leaves; cancelling takes the card back);</item>
/// <item>drag a DON!! over others to pick them up too, and let go on the Leader or a Character: <b>Give</b>;</item>
/// <item>drag from the Leader or a Character onto the opponent's Leader or a rested Character to attack it;</item>
/// <item>tap a card for its details: activate a skill there;</item>
/// <item>End Turn.</item>
/// </list>
/// Only what an offered request uses can be dragged, dropped, aimed at or pressed. What can still attack is lifted; the
/// cards with a skill to activate are outlined.
/// </summary>
public sealed class OnePieceMainPhaseStrategy(OnePieceInput input, OnePieceGivingDon giving, OnePieceMakingRoom makingRoom, ActionChoice offered)
{
    public static class Text
    {
        public static string Play = "Your main phase: drag cards from your hand to play them, DON!! onto a card to give them, and from a card onto an opponent's to attack; tap a card for its skills";
    }

    /// <summary>The regions a place shows while a card hovers over it.</summary>
    public static class Choices
    {
        public static readonly DropChoice Play = new("Play");
        public static readonly DropChoice Give = new("Give");
    }

    OnePiecePlayArea PlayArea => input.PlayArea;

    public async Task<Request> Answer()
    {
        if(giving.Next(offered) is { } give) return give;
        // A play taken back comes back here
        while(true)
        {
            if(await Next() is { } request) return request;
        }
    }

    private async Task<Request?> Next()
    {
        IGesture gesture;
        using(var scope = input.Board.Scope()
            .Drag(PlayArea.Hand, card => offered.Contains<PlayCardRequest>(play => play.Card.IsSame(card)))
            .DragTogether(PlayArea.DonArea, don => offered.Contains<AttachDonRequest>() && PlayArea.DonArea.OrientationOf(don) == Orientation.VERTICAL)
            .Drop(PlayArea.CharacterArea, (card, onto) => PlayOf(card) is not null ? [ Choices.Play ] : GiveTo(card, onto) is not null ? [ Choices.Give ] : [])
            .Drop(PlayArea.Leader, card => GiveTo(card, PlayArea.Leader.Card) is not null ? [ Choices.Give ] : [])
            .Drop(PlayArea.Stage, card => card is OnePieceStageCard && AbilityOf(card) is not null ? [ Choices.Play ] : [])
            .DropToActivate(card => card is OnePieceEventCard && AbilityOf(card) is not null)
            .Activatable((card, from, skill) => offered.CanActivate(card, from, skill) || offered.PlaysOf(card, skill).Any())
            .AimCards(PlayArea.CharacterArea, CanAttack, (card, target) => AttackBy(card, target) is not null)
            .Lift(PlayArea.CharacterArea, CanAttack)
            .Button(BoardButton.NextPhase)
            .Hint(Text.Play))
        {
            if(PlayArea.Leader.Card is { } leader && CanAttack(leader))
            {
                scope.Aim(PlayArea.Leader, target => AttackBy(leader, target) is not null).Lift([ PlayArea.Leader ]);
            }
            foreach(var zone in new ICardSpace[] { PlayArea.Leader, PlayArea.CharacterArea, PlayArea.Stage })
            {
                if(offered.Contains<ActivateSkillRequest>(use => use.From.IsSame(zone)))
                    scope.Usable(zone, card => offered.Contains<ActivateSkillRequest>(use => use.Card.IsSame(card)));
            }
            gesture = await scope.Next();
        }

        switch(gesture)
        {
            case ButtonPressed:
                return offered.GetSingle<EndPhaseRequest>();

            case CardDropped { Card: var card, Onto: var onto, To: var to } drop when drop.Choice.IsSame(Choices.Give):
                var unit = GiveTo(card, to.IsSame(PlayArea.Leader) ? PlayArea.Leader.Card : onto)
                    ?? throw new InvalidOperationException($"{drop} matches no offered DON!! to give. Offered: {offered}");
                giving.Start(unit.Character, drop.Count);
                return giving.Next(offered);
            case CardDropped { Card: var card, To: var to } when to.IsSame(PlayArea.CharacterArea):
                var play = PlayOf(card)!;
                if(await makingRoom.Ask(play)) return play;
                input.TakeBack(card, PlayArea.Hand);
                return null;
            case CardDropped { Card: var card }:
                return AbilityOf(card);
            case CardDroppedToActivate { Card: var card }:
                return AbilityOf(card);

            case Aimed aimed:
                return AttackBy(aimed.Card ?? PlayArea.Leader.Card!, aimed.Target)
                    ?? throw new InvalidOperationException($"{aimed} matches no offered attack. Offered: {offered}");

            case SkillActivated { Card: var card, Skill: var skill } when offered.PlaysOf(card, skill).FirstOrDefault() is { } use:
                return use;
            case SkillActivated activated:
                return offered.GetActivation(activated.Card, activated.From, activated.Skill);

            case var other:
                throw new InvalidOperationException($"{nameof(OnePieceMainPhaseStrategy)} allowed {other} but doesn't handle it");
        }
    }

    private PlayUnitRequest? PlayOf(CardBase card) => offered.OfType<PlayUnitRequest>().FirstOrDefault(play => play.Card.IsSame(card));
    private PlayAbilityRequest? AbilityOf(CardBase card) => offered.OfType<PlayAbilityRequest>().FirstOrDefault(play => play.Card.IsSame(card));

    // A dragged DON!! given to this card of yours; null for any other card, or over none
    private AttachDonRequest? GiveTo(CardBase dragged, CardBase? onto) => dragged is OnePieceDonCard && onto is not null
        ? offered.OfType<AttachDonRequest>().FirstOrDefault(give => give.Character.Card.IsSame(onto)) : null;

    private bool CanAttack(CardBase card) => offered.Contains<AttackRequest>(attack => attack.Attacker.Card.IsSame(card));

    // The offered attack by this card on the one aimed at: the Leader, or one of the row's Characters
    private AttackRequest? AttackBy(CardBase attacker, AimTarget target)
    {
        var aimedAt = target switch
        {
            CardTarget one => one.Card,
            ZoneTarget { Zone: Leader leader } => leader.Card,
            _ => null,
        };
        return aimedAt is null ? null : offered.OfType<AttackRequest>()
            .FirstOrDefault(attack => attack.Attacker.Card.IsSame(attacker) && attack.UnitTargets.Any(unit => unit.Card.IsSame(aimedAt)));
    }
}
