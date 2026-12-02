using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;

/// <summary>
/// The main phase by touch, for the turn player:
/// <list type="bullet">
/// <item>drag a Debut from the hand onto the back stage: <b>Place</b>;</item>
/// <item>drag a member from the hand onto a member on stage (center, collab, back stage): <b>Bloom</b>;</item>
/// <item>drag a mascot, tool or fan onto a member: <b>Attach</b>; drag any other support onto the resolution slot: <b>Play</b>;</item>
/// <item>drag a back stage member onto the collab position: <b>Collab</b>; onto the center: <b>Baton Pass</b> (then pick the cheers to archive);</item>
/// <item>tap a card for its details: activate an oshi or member skill there;</item>
/// <item>Next Phase.</item>
/// </list>
/// A drop on the back stage that could be for several members asks which one on the field selection screen. Only what
/// an offered request uses can be dragged, dropped or pressed.
/// </summary>
public sealed class HololiveMainPhaseStrategy(HololiveInput input, Offered offered)
{
    public static class Text
    {
        public static string Play = "Your main phase: drag cards from your hand onto your stage, a back member onto the collab or center, tap a card for its skills";
        public static string BloomWhich = "Pick the member to bloom";
        public static string AttachWhich = "Pick the member to attach it to";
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
        public static readonly DropChoice Play = new("Play");
    }

    HololivePlayArea PlayArea => input.PlayArea;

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
        IGesture gesture;
        using(var scope = input.Board.Scope()
            .Drag(PlayArea.Hand, CanPlayFromHand)
            .Drag(PlayArea.Back, CanMoveFromBack)
            .Activatable(offered.CanActivate)
            .Button(BoardButton.NextPhase)
            .Hint(Text.Play))
        {
            foreach(var position in Positions) scope.Drop(position, card => DropChoices(card, position));
            scope.Drop(PlayArea.Resolution, card => CanPlay(card) ? [ Choices.Play ] : []);
            gesture = await scope.Next();
        }

        switch(gesture)
        {
            case ButtonPressed:
                return offered.EndPhase;

            case CardDropped { Card: var card } drop when ReferenceEquals(drop.Choice, Choices.Place):
                return offered.One<PlaceMemberRequest>(place => ReferenceEquals(place.Card, card), "Placing");
            case CardDropped { Card: var card, To: var to } drop when ReferenceEquals(drop.Choice, Choices.Bloom):
                return await OnMember(Blooms(card, to), bloom => bloom.HolomemInPlay, Text.BloomWhich);
            case CardDropped { Card: var card, To: var to } drop when ReferenceEquals(drop.Choice, Choices.Attach):
                return await OnMember(Attaches(card, to), attach => attach.Holder, Text.AttachWhich);
            case CardDropped { Card: var card } drop when ReferenceEquals(drop.Choice, Choices.Collab):
                return offered.One<CollabRequest>(collab => ReferenceEquals(collab.Card, card), "Collabing");
            case CardDropped { Card: var card } drop when ReferenceEquals(drop.Choice, Choices.BatonPass):
                return offered.One<BatonPassOffer>(pass => ReferenceEquals(pass.NewCenter, card), "Baton passing");
            case CardDropped { Card: var card } drop when ReferenceEquals(drop.Choice, Choices.Play):
                return await PlaySupport(card);

            case SkillActivated activated:
                return offered.Activation(activated.Card, activated.From, activated.Skill);

            case var other:
                throw new InvalidOperationException($"{nameof(HololiveMainPhaseStrategy)} allowed {other} but doesn't handle it");
        }
    }

    // The stage's positions, where members are
    private IEnumerable<ICardSpace> Positions => [ PlayArea.Center, PlayArea.Collab, PlayArea.Back ];

    // The members in a position (the back stage holds several)
    private static IEnumerable<CardInPlay> MembersIn(ICardSpace position) => position switch
    {
        PerformerPosition { InPlay: { } member } => [ member ],
        BackPosition back => back.CardsInPlay.OfType<CardInPlay>(),
        _ => [],
    };

    private static bool IsIn(CardInPlay member, ICardSpace position) => MembersIn(position).Any(inPosition => ReferenceEquals(inPosition, member));

    private IEnumerable<BloomMemberRequest> Blooms(CardBase card, ICardSpace position)
        => offered.Of<BloomMemberRequest>().Where(bloom => ReferenceEquals(bloom.BloomCard, card) && IsIn(bloom.HolomemInPlay, position));

    private IEnumerable<AttachRequest> Attaches(CardBase card, ICardSpace position)
        => offered.Of<AttachRequest>().Where(attach => ReferenceEquals(attach.Attaching, card) && IsIn(attach.Holder, position));

    private bool CanPlay(CardBase card) => offered.Any<PlayAbilityRequest>(play => ReferenceEquals(play.Card, card));

    private bool CanPlayFromHand(CardBase card)
        => offered.Any<PlaceMemberRequest>(place => ReferenceEquals(place.Card, card))
        || offered.Any<BloomMemberRequest>(bloom => ReferenceEquals(bloom.BloomCard, card))
        || offered.Any<AttachRequest>(attach => ReferenceEquals(attach.Attaching, card))
        || CanPlay(card);

    private bool CanMoveFromBack(CardBase card)
        => offered.Any<CollabRequest>(collab => ReferenceEquals(collab.Card, card))
        || offered.Any<BatonPassOffer>(pass => ReferenceEquals(pass.NewCenter, card));

    // What a card can be dropped on this position as: the offered requests with that card and position
    private IReadOnlyList<DropChoice> DropChoices(CardBase card, ICardSpace position)
    {
        List<DropChoice> choices = [];
        if(position is BackPosition && offered.Any<PlaceMemberRequest>(place => ReferenceEquals(place.Card, card))) choices.Add(Choices.Place);
        if(Blooms(card, position).Any()) choices.Add(Choices.Bloom);
        if(Attaches(card, position).Any()) choices.Add(Choices.Attach);
        if(position is CollabPosition && offered.Any<CollabRequest>(collab => ReferenceEquals(collab.Card, card))) choices.Add(Choices.Collab);
        if(position is CenterPosition && offered.Any<BatonPassOffer>(pass => ReferenceEquals(pass.NewCenter, card))) choices.Add(Choices.BatonPass);
        return choices;
    }

    // The request for the one member it fits; for several (the back stage), the member tapped on the field selection screen
    private async Task<Request?> OnMember<TRequest>(IEnumerable<TRequest> fits, Func<TRequest, CardInPlay> memberOf, string hint) where TRequest : Request
    {
        var requests = fits.ToList();
        if(requests.Count == 1) return requests[0];
        var members = requests.Select(request => memberOf(request).Card).Distinct(ReferenceEqualityComparer.Instance).Cast<CardBase>().ToList();
        var picked = await input.Screens.FieldSelect.PickCardsOnField(members, 1, 1, hint, canCancel: true);
        if(picked.Count == 0) return null;
        return requests.First(request => ReferenceEquals(memberOf(request).Card, picked[0]));
    }

    // A support played onto the resolution slot; a card with several effects asks which
    private async Task<Request> PlaySupport(CardBase card)
    {
        var plays = offered.Of<PlayAbilityRequest>().Where(play => ReferenceEquals(play.Card, card)).ToList();
        if(plays.Count == 1) return plays[0];
        return await Prompts.Choose(input.DialogParent, Text.EffectWhich,
            plays.Select(play => new Prompts.Option<PlayAbilityRequest>(play.Effect?.ToString() ?? card.Name, play)).ToList());
    }
}
