using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Hololive;

/// <summary>
/// The performance step by touch, for the turn player: drag from the center or the collab onto the opponent's member to
/// perform an art on it. Only a member an offered art can reach shows the line and its marker; let go anywhere else,
/// nothing happens. A drop on the back stage that could be for several members asks which one on the field selection
/// screen; when several arts reach the member, a list asks which (with the damage each would deal). Next Phase ends it.
/// </summary>
public sealed class HololivePerformanceStrategy(HololiveInput input, Offered offered)
{
    public static class Text
    {
        public static string Perform = "Performance: drag your center or collab onto the member to perform an art on";
        public static string TargetWhich = "Pick the member to perform on";
        public static string ArtWhich = "Perform which art?";
    }

    HololivePlayArea PlayArea => input.PlayArea;
    HololivePlayArea Opponent => input.OpponentPlayArea;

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
        using(var scope = input.Board.Scope().Button(BoardButton.NextPhase).Hint(Text.Perform))
        {
            foreach(var from in PlayArea.PerformingMembers.Where(position => Arts(position).Any()))
            {
                scope.Aim(from, target => target is ZoneTarget { Zone: var aimed } && ArtsOn(from, aimed).Any());
            }
            gesture = await scope.Next();
        }

        if(gesture is not Aimed { From: PerformerPosition performer, Target: ZoneTarget { Zone: var zone } }) return offered.EndPhase;

        var arts = ArtsOn(performer, zone).ToList();
        var targets = arts.SelectMany(art => art.UnitTargets).Where(target => IsIn(target, zone))
            .Select(target => target.Card).Distinct(ReferenceEqualityComparer.Instance).Cast<CardBase>().ToList();
        if(targets.Count > 1)
        {
            var picked = await input.Screens.FieldSelect.PickCardsOnField(targets, 1, 1, Text.TargetWhich, canCancel: true);
            if(picked.Count == 0) return null;
            arts = arts.Where(art => art.UnitTargets.Any(target => ReferenceEquals(target.Card, picked[0]))).ToList();
        }
        if(arts.Count == 1) return arts[0];
        return await Prompts.Choose(input.DialogParent, Text.ArtWhich, arts.Select(art => new Prompts.Option<AttackRequest<HololiveArt>>(Label(art), art)).ToList());
    }

    // The offered arts performed from a position
    private IEnumerable<AttackRequest<HololiveArt>> Arts(PerformerPosition from)
        => offered.Of<AttackRequest<HololiveArt>>().Where(art => from.InPlay is { } member && ReferenceEquals(art.Attacker, member));

    // The offered arts from a position on the opponent's members in a zone
    private IEnumerable<AttackRequest<HololiveArt>> ArtsOn(PerformerPosition from, ICardSpace zone)
        => Arts(from).Where(art => art.UnitTargets.Any(target => IsIn(target, zone)));

    // Whether a member is in one of the opponent's positions
    private bool IsIn(CardInPlay member, ICardSpace zone) => zone switch
    {
        PerformerPosition position => (ReferenceEquals(position, Opponent.Center) || ReferenceEquals(position, Opponent.Collab)) && ReferenceEquals(position.InPlay, member),
        BackPosition back => ReferenceEquals(back, Opponent.Back) && back.CardsInPlay.Any(inBack => ReferenceEquals(inBack, member)),
        _ => false,
    };

    // "Name: 50 damage", as the performance would work it out now
    private string Label(AttackRequest<HololiveArt> art)
        => $"{art.Way.Name}: {input.Session.ArtDamage(art.Player, art.Attacker, art.Way, art.UnitTargets.First())} damage";
}
