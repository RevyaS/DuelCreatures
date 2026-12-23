using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames;
using ArC.CardGames.Setup;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;
using ArC.CardGames.Predefined.Common;
using ArC.CardGames.Rules;

/// <summary>
/// The main phase by touch, for the turn player:
/// <list type="bullet">
/// <item>drag a Debut from the hand onto the back stage: <b>Place</b>;</item>
/// <item>drag a member from the hand onto the member on stage to bloom (center, collab, or that back stage member): <b>Bloom</b>;</item>
/// <item>drag a mascot, tool or fan onto the member to attach it to: <b>Attach</b>; drag any other support onto the
/// board's SkillActivationArea to play it, or press its effect in its details;</item>
/// <item>drag a back stage member onto the collab position: <b>Collab</b>; onto the center: <b>Baton Pass</b> (then pick the cheers to archive);</item>
/// <item>tap a card for its details: activate an oshi or member skill there;</item>
/// <item>Next Phase.</item>
/// </list>
/// Only what an offered request uses can be dragged, dropped or pressed.
/// </summary>
public sealed class HololiveMainPhaseStrategy(HololiveInput input, ActionChoice offered)
{
    public static class Text
    {
        public static string Play = "Your main phase: drag members onto your stage or the member to bloom, supports into the middle to play them, a back member onto the collab or center; tap a card for its skills";
        public static string EffectWhich = "Play which effect?";
    }

    /// <summary>The regions a stage position splits into while a card hovers over it.</summary>
    public static class Choices
    {
        public static readonly DropChoice Place = new("Place");
        public static readonly DropChoice Bloom = new("Bloom");
        public static readonly DropChoice Attach = new("Attach");
        public static readonly DropChoice Collab = new("Collab");
        public static readonly DropChoice BatonPass = new("Baton Pass");
    }

    HololivePlayArea PlayArea => input.PlayArea;

    public async Task<Request> Answer()
    {
        IGesture gesture;
        using(var scope = input.Board.Scope()
            .Drag(PlayArea.Hand, CanPlayFromHand)
            .Drag(PlayArea.Back, CanMoveFromBack)
            .DropToActivate(CanPlay)
            .Activatable((card, from, skill) => offered.CanActivate(card, from, skill) || PlaysOf(card, skill).Any())
            .Button(BoardButton.NextPhase)
            .Hint(Text.Play))
        {
            foreach(var position in Positions) scope.Drop(position, (card, onto) => DropChoices(card, position, onto));
            gesture = await scope.Next();
        }

        switch(gesture)
        {
            case ButtonPressed:
                return offered.GetSingle<EndPhaseRequest>();

            case CardDropped { Card: var card } drop when drop.Choice.IsSame(Choices.Place):
                return offered.GetSingle<PlayUnitRequest>(play => IsPlacement(play, card));
            case CardDropped { Card: var card, To: var to, Onto: var onto } drop when drop.Choice.IsSame(Choices.Bloom):
                return Blooms(card, to, onto).First();
            case CardDropped { Card: var card, To: var to, Onto: var onto } drop when drop.Choice.IsSame(Choices.Attach):
                return Attaches(card, to, onto).First();
            case CardDropped { Card: var card } drop when drop.Choice.IsSame(Choices.Collab):
                return offered.GetSingle<CollabRequest>(collab => collab.Card.IsSame(card));
            case CardDropped { Card: var card } drop when drop.Choice.IsSame(Choices.BatonPass):
                return offered.GetSingle<BatonPassOffer>(pass => pass.NewCenter.IsSame(card));
            case CardDroppedToActivate { Card: var card }:
                return await PlaySupport(card);

            case SkillActivated { Card: var card, Skill: var skill } when PlaysOf(card, skill).FirstOrDefault() is { } play:
                return play;
            case SkillActivated activated:
                return offered.GetActivation(activated.Card, activated.From, activated.Skill);

            case var other:
                throw new InvalidOperationException($"{nameof(HololiveMainPhaseStrategy)} allowed {other} but doesn't handle it");
        }
    }

    private IEnumerable<ICardSpace> Positions => [ PlayArea.Center, PlayArea.Collab, PlayArea.Back ];

    // The members in a position (the back stage holds several)
    private static IEnumerable<CardInPlay> MembersIn(ICardSpace position) => position switch
    {
        PerformerPosition { InPlay: { } member } => [ member ],
        BackPosition back => back.CardsInPlay.OfType<CardInPlay>(),
        _ => [],
    };

    // Whether a card dropped on a position, onto one of its cards (a back stage member) or onto none (a one-member
    // position), is for this member: the card it was let go on, or the position's only member
    private static bool IsTarget(CardInPlay member, ICardSpace position, CardBase? onto)
        => onto is not null
            ? member.Card.IsSame(onto)
            : position is PerformerPosition && MembersIn(position).Any(inPosition => inPosition.IsSame(member));

    private static bool IsPlacement(PlayUnitRequest play, CardBase card) => play.Card.IsSame(card) && play.Mechanic is HololivePlacement;

    // The offered blooms into this card (one per member it can go onto)
    private IEnumerable<PlayUnitRequest> Blooms(CardBase card, ICardSpace position, CardBase? onto)
        => offered.WhereOf<PlayUnitRequest>(play => play.Card.IsSame(card)
            && play.Mechanic is HololiveBloom { Onto: { } member } && IsTarget(member, position, onto));

    private IEnumerable<AttachRequest> Attaches(CardBase card, ICardSpace position, CardBase? onto)
        => offered.WhereOf<AttachRequest>(attach => attach.Attaching.IsSame(card) && IsTarget(attach.Holder, position, onto));

    private bool CanPlay(CardBase card) => offered.Contains<PlayAbilityRequest>(play => play.Card.IsSame(card));

    // The offered plays of a support for this effect, pressed in its details
    private IEnumerable<PlayAbilityRequest> PlaysOf(CardBase card, ISkill skill)
        => offered.WhereOf<PlayAbilityRequest>(play => play.Card.IsSame(card) && (play.Effect is null || play.Effect.IsSame(skill)));

    private bool CanPlayFromHand(CardBase card)
        => offered.Contains<PlayUnitRequest>(play => play.Card.IsSame(card))
        || offered.Contains<AttachRequest>(attach => attach.Attaching.IsSame(card))
        || CanPlay(card);

    private bool CanMoveFromBack(CardBase card)
        => offered.Contains<CollabRequest>(collab => collab.Card.IsSame(card))
        || offered.Contains<BatonPassOffer>(pass => pass.NewCenter.IsSame(card));

    // What a card can be dropped on this position as, over the member under the pointer (onto): the offered requests
    // with that card, position and member
    private IReadOnlyList<DropChoice> DropChoices(CardBase card, ICardSpace position, CardBase? onto)
    {
        List<DropChoice> choices = [];
        if(position is BackPosition && offered.Contains<PlayUnitRequest>(play => IsPlacement(play, card))) choices.Add(Choices.Place);
        if(Blooms(card, position, onto).Any()) choices.Add(Choices.Bloom);
        if(Attaches(card, position, onto).Any()) choices.Add(Choices.Attach);
        if(position is CollabPosition && offered.Contains<CollabRequest>(collab => collab.Card.IsSame(card))) choices.Add(Choices.Collab);
        if(position is CenterPosition && offered.Contains<BatonPassOffer>(pass => pass.NewCenter.IsSame(card))) choices.Add(Choices.BatonPass);
        return choices;
    }

    // A support let go on the SkillActivationArea; a card with several effects asks which
    private async Task<Request> PlaySupport(CardBase card)
    {
        var plays = offered.WhereOf<PlayAbilityRequest>(play => play.Card.IsSame(card)).ToList();
        if(plays.Count == 1) return plays[0];
        return await Prompts.Choose(input.DialogParent, Text.EffectWhich,
            plays.Select(play => new Prompts.Option<PlayAbilityRequest>(play.Effect?.ToString() ?? card.Name, play)).ToList());
    }
}
