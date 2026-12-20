using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.YuGiOh;
using ArC.CardGames.Skills;
using ArC.CardGames.Rules;

/// <summary>
/// The Main Phase by touch, for the turn player:
/// <list type="bullet">
/// <item>drag a monster from the hand onto a monster zone, on Summon or Set (a tribute summon then asks for its tributes: tap them, Confirm);</item>
/// <item>drag a spell onto a spell &amp; trap zone (or a field spell onto the Field Zone), on its one region named by the ways it can go (Activate/Set, Activate or Set); with both, the card choice panel asks which; a trap, on Set;</item>
/// <item>swipe a monster left for Defense Position, right for Attack Position (a face-down one is Flip Summoned);</item>
/// <item>tap a card for its details: activate an effect there, Activate a Set card, or Xyz or Link Summon a monster
/// from the Extra Deck's list (then tap its materials, Confirm), or Special Summon a monster its own way (a Contact Fusion from
/// the Extra Deck, a tribute procedure from the hand: its text is a row of the details, picked like a skill, used with
/// Alternative Summon; then tap the monsters it uses, then its zone, when there's a choice);</item>
/// <item>Next Phase, or End Phase.</item>
/// </list>
/// Only what an offered request uses can be dragged, dropped, swiped or pressed.
/// </summary>
public sealed class YuGiOhMainPhaseStrategy(YuGiOhInput input, Offered offered)
{
    public static class Text
    {
        public static string Play = "Your Main Phase: drag a card to play it, tap a card for its effects, swipe a monster to change its position";
        public static string Tributes = "Tribute";
        public static string Materials = "Xyz Materials";
        public static string Zone = "Tap the zone to summon it to";
        public static string SummonOrSet = "Summon or Set?";
        public static string ActivateOrSet = "Activate or Set?";
        public static string AlternativeMaterials(int count) => $"Choose the {count} monster(s) to use";
        public static string AlternativeZone = "Tap the zone to Special Summon it to";
    }

    /// <summary>
    /// What a card from the hand can be played as. A zone takes it as one region (<see cref="Play"/>); when it could go
    /// two ways, the card choice panel then asks which (the card as it would be: Summon or Activate face up, Set face down).
    /// </summary>
    public static class Choices
    {
        public static readonly DropChoice Play = new("Play");
        public static readonly DropChoice Summon = new("Summon");
        public static readonly DropChoice Set = new("Set");
        public static readonly DropChoice ActivateOrSet = new("Activate/Set");
        public static readonly DropChoice Activate = new("Activate");
    }

    /// <summary>What the card details offer beside effects.</summary>
    public static class Commands
    {
        public static readonly CardCommand XyzSummon = new("Xyz Summon");
        public static readonly CardCommand LinkSummon = new("Link Summon");
        public static readonly CardCommand ActivateSet = new("Activate");
    }

    YuGiOhPlayArea PlayArea => input.PlayArea;

    public async Task<Request> Answer()
    {
        IGesture gesture;
        using(var scope = input.Board.Scope()
            .Drag(PlayArea.Hand, CanPlayFromHand)
            .Activatable(CanActivate)
            .Commands(CommandsFor)
            .Button(BoardButton.NextPhase)
            .Hint(Text.Play))
        {
            if(offered.Any<SkipToEndPhaseRequest>(_ => true)) scope.Button(BoardButton.EndPhase);
            foreach(var zone in PlayArea.MonsterZones) scope.Drop(zone, card => AsPlay(MonsterChoices(card, zone)));
            foreach(var zone in PlayArea.SpellAndTrapZones.Append<SpellAndTrapSpace>(PlayArea.FieldZone)) scope.Drop(zone, card => AsSpellPlay(SpellTrapChoices(card, zone)));
            foreach(var zone in PlayArea.ControlledMonsterZones) scope.Swipe(zone, direction => SwipeAction(zone, direction) is not null);
            MarkUsable(scope);
            gesture = await scope.Next();
        }

        switch(gesture)
        {
            case ButtonPressed { Button: BoardButton.NextPhase }:
                return offered.EndPhase;
            case ButtonPressed { Button: BoardButton.EndPhase }:
                return offered.Of<SkipToEndPhaseRequest>().Single();

            case CardDropped { Card: var monster, To: MonsterZone zone }:
                return await PickPlay(monster, MonsterChoices(monster, zone), Text.SummonOrSet) is { } monsterPlay
                    ? Summon(monster, zone, setting: ReferenceEquals(monsterPlay, Choices.Set))
                    : await Answer();
            case CardDropped { Card: var card, To: SpellAndTrapSpace zone }:
                var spellPlay = await PickPlay(card, SpellTrapChoices(card, zone), Text.ActivateOrSet);
                if(spellPlay is null) return await Answer();
                return ReferenceEquals(spellPlay, Choices.Activate)
                    ? offered.One<PlayAbilityRequest>(play => ReferenceEquals(play.Card, card) && ReferenceEquals(play.To, zone), $"Activating {card.Name}")
                    : offered.One<SetCardRequest>(set => ReferenceEquals(set.Card, card) && ReferenceEquals(set.To, zone), $"Setting {card.Name}");

            case ZoneSwiped { Zone: MonsterZone zone } swipe:
                return SwipeAction(zone, swipe.Direction)!;

            case CommandPressed { Command: var command, Card: var xyz } when ReferenceEquals(command, Commands.XyzSummon):
                input.CardList.Hide();
                return XyzSummonOf(xyz);
            case CommandPressed { Command: var command, Card: var link } when ReferenceEquals(command, Commands.LinkSummon):
                input.CardList.Hide();
                return LinkPlays(link).First();
            case CommandPressed { Command: var command, From: SpellAndTrapZone zone } when ReferenceEquals(command, Commands.ActivateSet):
                return offered.One<ActivateSetRequest>(activation => ReferenceEquals(activation.Zone, zone), "Activating a Set card");

            case SkillActivated { Skill: AlternativeSummonSkill alternative, Card: var summoned }:
                input.CardList.Hide();
                return await AlternativeSummonOf(summoned, alternative.Summon) ?? await Answer();
            case SkillActivated activation:
                input.CardList.Hide();
                return offered.Activation(activation.Card, activation.From, activation.Skill);

            case var other:
                throw new InvalidOperationException($"{nameof(YuGiOhMainPhaseStrategy)} allowed {other} but doesn't handle it");
        }
    }

    #region Summons
    // The offered Normal Summon or Set of the monster (ArC offers one per monster, its zone left open)
    private PlayUnitRequest? NormalPlay(CardBase card, bool setting)
        => offered.Of<PlayUnitRequest>().FirstOrDefault(play => ReferenceEquals(play.Card, card)
            && (setting ? play.Mechanic is NormalSet : play.Mechanic is NormalSummon));

    // What a monster from the hand can be dropped on this zone as: an empty zone takes any offered summon or set; an
    // occupied one of the player's only a tribute summon or set (its monster can be one of the tributes)
    private IReadOnlyList<DropChoice> MonsterChoices(CardBase card, MonsterZone zone)
    {
        bool Takes(PlayUnitRequest? play) => play is not null
            && (zone.Card is null || card is YuGiOhNormalMonsterCard monster && YuGiOhGameRules.TributesNeeded(monster) > 0 && Refs.Has(PlayArea.ControlledMonsterZones, zone));
        List<DropChoice> choices = [];
        if(Takes(NormalPlay(card, setting: false))) choices.Add(Choices.Summon);
        if(Takes(NormalPlay(card, setting: true))) choices.Add(Choices.Set);
        return choices;
    }

    // The offered summon (or set) of the monster, onto the zone it was dropped on; ArC asks for its tributes
    private Request Summon(CardBase monster, MonsterZone zone, bool setting)
    {
        var play = NormalPlay(monster, setting)
            ?? throw new InvalidOperationException($"No offered {(setting ? "Set" : "Normal Summon")} of {monster.Name}. Offered: {offered.Describe()}");
        return play with { To = zone };
    }

    private bool XyzPlaysOffered => offered.Any<PlayUnitRequest>(play => play.Mechanic is ArC.CardGames.YuGiOh.XyzSummon);

    private IEnumerable<PlayUnitRequest> XyzPlays(CardBase xyz)
        => offered.Of<PlayUnitRequest>().Where(play => ReferenceEquals(play.Card, xyz) && play.Mechanic is ArC.CardGames.YuGiOh.XyzSummon);

    private bool LinkPlaysOffered => offered.Any<PlayUnitRequest>(play => play.Mechanic is ArC.CardGames.YuGiOh.LinkSummon);

    // ArC asks for its materials, then its zone
    private IEnumerable<PlayUnitRequest> LinkPlays(CardBase link)
        => offered.Of<PlayUnitRequest>().Where(play => ReferenceEquals(play.Card, link) && play.Mechanic is ArC.CardGames.YuGiOh.LinkSummon);

    // The offered Xyz Summon of the monster (its own materials before an alternative's); ArC asks for its materials, then its zone
    private Request XyzSummonOf(CardBase xyz)
        => XyzPlays(xyz).OrderBy(play => ((ArC.CardGames.YuGiOh.XyzSummon)play.Mechanic).Alternative is null ? 0 : 1).First();
    #endregion

    #region Alternative summons
    // A monster's own way to be Special Summoned (its AlternativeSummons): a Contact Fusion from the Extra Deck, or a
    // tribute procedure from the hand. ArC offers one request per set of monsters used and zone.
    private IReadOnlyList<(Request Request, IReadOnlyList<MonsterZone> Used, MonsterZone Zone)> AlternativeSummons(CardBase monster, AlternativeSummon summon)
        => [ ..offered.Of<ContactFusionRequest>().Where(request => ReferenceEquals(request.Monster, monster) && ReferenceEquals(request.Procedure, summon)).Select(request => ((Request)request, request.Materials, request.Zone)),
             ..offered.Of<TributeProcedureRequest>().Where(request => ReferenceEquals(request.Monster, monster) && ReferenceEquals(request.Procedure, summon)).Select(request => ((Request)request, request.Tributes, request.Zone)) ];

    private bool HasAlternativeSummon(CardBase monster)
        => offered.Any<ContactFusionRequest>(request => ReferenceEquals(request.Monster, monster))
        || offered.Any<TributeProcedureRequest>(request => ReferenceEquals(request.Monster, monster));

    // A skill offered now, or a monster's own Special Summon (its details' row) when ArC offers it from where the card is
    private bool CanActivate(CardBase card, ICardSpace? from, ISkill skill) => skill is AlternativeSummonSkill alternative
        ? (ReferenceEquals(from, PlayArea.Hand) || ReferenceEquals(from, PlayArea.ExtraMonsterDeck)) && AlternativeSummons(card, alternative.Summon).Count > 0
        : offered.CanActivate(card, from, skill);

    // The monsters it uses (when there's a choice) on the enlarged field, then its zone (when there's a choice); null when cancelled
    private async Task<Request?> AlternativeSummonOf(CardBase monster, AlternativeSummon summon)
    {
        var ways = AlternativeSummons(monster, summon);
        bool Same(IReadOnlyList<MonsterZone> used, IReadOnlyList<ICardSpace> picked)
            => used.Count == picked.Count && used.All(zone => Refs.Has(picked, zone));

        if(ways.Select(way => way.Used).Distinct(new ZoneSetComparer()).Count() > 1)
        {
            var candidates = ways.SelectMany(way => way.Used).Distinct(ReferenceEqualityComparer.Instance).Cast<ICardSpace>().ToList();
            int fewest = ways.Min(way => way.Used.Count), most = ways.Max(way => way.Used.Count);
            while(true)
            {
                var picked = await input.Screens.FieldSelect.ChooseZones(candidates, fewest, most, Text.AlternativeMaterials(most), canCancel: true);
                if(picked.Count == 0) return null;
                var fitting = ways.Where(way => Same(way.Used, picked)).ToList();
                if(fitting.Count == 0) continue;
                ways = fitting;
                break;
            }
        }

        if(ways.Count == 1) return ways[0].Request;
        var zone = (await input.Screens.FieldSelect.ChooseZones(ways.Select(way => (ICardSpace)way.Zone).Distinct(ReferenceEqualityComparer.Instance).Cast<ICardSpace>().ToList(), 1, 1, Text.AlternativeZone, canCancel: true)).SingleOrDefault();
        return zone is null ? null : ways.First(way => ReferenceEquals(way.Zone, zone)).Request;
    }

    // Sets of zones, the same whatever their order
    private sealed class ZoneSetComparer : IEqualityComparer<IReadOnlyList<MonsterZone>>
    {
        public bool Equals(IReadOnlyList<MonsterZone>? a, IReadOnlyList<MonsterZone>? b)
            => a is not null && b is not null && a.Count == b.Count && a.All(zone => Refs.Has(b, zone));
        public int GetHashCode(IReadOnlyList<MonsterZone> zones) => zones.Count;
    }
    #endregion

    #region Usable marks
    // Marks what can be used now: the hand cards with an effect usable there, the field cards with an effect or a
    // Set card's activation, and the piles (Extra Deck, Graveyard, banished, Deck) holding a card with one
    private void MarkUsable(InputScope scope)
    {
        // Only a card with an effect usable from the hand; spells, and cards that can only be summoned or Set, aren't marked
        scope.Usable(PlayArea.Hand, card => HasActivation(card, PlayArea.Hand) || HasAlternativeSummon(card));
        var places = offered.Of<ActivateSkillRequest>().Select(activation => activation.From)
            .Concat(offered.Of<ActivateSetRequest>().Select(activation => (ICardSpace)activation.Zone))
            .Concat(XyzPlaysOffered || LinkPlaysOffered || offered.Any<ContactFusionRequest>(_ => true) ? [ PlayArea.ExtraMonsterDeck ] : [])
            .Where(place => !ReferenceEquals(place, PlayArea.Hand))
            .Distinct(ReferenceEqualityComparer.Instance).Cast<ICardSpace>();
        ICardSpace[] field = [ ..PlayArea.ControlledMonsterZones, ..PlayArea.SpellAndTrapZones, PlayArea.FieldZone ];
        foreach(var place in places)
        {
            // A field card is marked itself; a pile whose cards don't show (Extra Deck, Graveyard, ...) as a whole
            if(Refs.Has(field, place)) scope.Usable(place, card => HasActivation(card, place) || CommandsFor(card, place).Any());
            else scope.Usable(place);
        }
    }

    private bool HasActivation(CardBase card, ICardSpace from)
        => offered.Any<ActivateSkillRequest>(activation => ReferenceEquals(activation.Card, card) && ReferenceEquals(activation.From, from));
    #endregion

    // One region for any way the card can go there; none when it can't
    private static IReadOnlyList<DropChoice> AsPlay(IReadOnlyList<DropChoice> ways) => ways.Count > 0 ? [ Choices.Play ] : [];

    // A spell's one region, named by the ways it can go: "Activate/Set" (the card choice panel then asks), or the only one
    private static IReadOnlyList<DropChoice> AsSpellPlay(IReadOnlyList<DropChoice> ways) => ways.Count > 1 ? [ Choices.ActivateOrSet ] : ways;

    // The way the dropped card goes: the only one, or the one picked on the card choice panel (null: tapped outside, nothing played)
    private async Task<DropChoice?> PickPlay(CardBase card, IReadOnlyList<DropChoice> ways, string question)
    {
        if(ways.Count == 1) return ways[0];
        var choices = ways.Select(way => new CardChoice<DropChoice>(way, way.ToString(),
            FaceUp: !ReferenceEquals(way, Choices.Set),
            Sideways: ReferenceEquals(way, Choices.Set) && card is YuGiOhMonsterCard)).ToList();
        var sleeve = input.ViewOf(PlayArea.Deck).Sleeve;
        return (await input.CardChoice.Choose(card, question, choices, cancellable: true, sleeve))?.Value;
    }

    // A spell can be activated or Set, a trap only Set: as the offered requests say for this card and zone
    private IReadOnlyList<DropChoice> SpellTrapChoices(CardBase card, SpellAndTrapSpace zone)
    {
        List<DropChoice> choices = [];
        if(offered.Any<PlayAbilityRequest>(play => ReferenceEquals(play.Card, card) && ReferenceEquals(play.To, zone))) choices.Add(Choices.Activate);
        if(offered.Any<SetCardRequest>(set => ReferenceEquals(set.Card, card) && ReferenceEquals(set.To, zone))) choices.Add(Choices.Set);
        return choices;
    }

    private bool CanPlayFromHand(CardBase card)
        => NormalPlay(card, setting: false) is not null || NormalPlay(card, setting: true) is not null
        || offered.Any<PlayAbilityRequest>(play => ReferenceEquals(play.Card, card))
        || offered.Any<SetCardRequest>(set => ReferenceEquals(set.Card, card));

    // Left: to Defense Position. Right: to Attack Position, or a Flip Summon of a face-down monster. The direction is read
    // from the board; whether it's allowed, from the offered requests
    private Request? SwipeAction(MonsterZone zone, GestureDetector.SwipeDirection direction)
    {
        if(zone.Card is null) return null;
        var change = offered.Of<ChangePositionRequest>().FirstOrDefault(request => ReferenceEquals(request.Zone, zone));
        var flip = offered.Of<FlipSummonRequest>().FirstOrDefault(request => ReferenceEquals(request.Zone, zone));
        return direction switch
        {
            GestureDetector.SwipeDirection.Left when zone.IsInAttackPosition => change,
            GestureDetector.SwipeDirection.Right when !zone.Card.IsFaceUp => flip,
            GestureDetector.SwipeDirection.Right when !zone.IsInAttackPosition => change,
            _ => null,
        };
    }

    // An Xyz or Link monster in the player's Extra Deck that an offered Xyz or Link Summon brings out; a Set card an offered activation turns face up
    private IEnumerable<CardCommand> CommandsFor(CardBase card, ICardSpace? from)
    {
        if(ReferenceEquals(from, PlayArea.ExtraMonsterDeck) && XyzPlays(card).Any())
        {
            yield return Commands.XyzSummon;
        }
        if(ReferenceEquals(from, PlayArea.ExtraMonsterDeck) && LinkPlays(card).Any())
        {
            yield return Commands.LinkSummon;
        }
        if(from is SpellAndTrapZone zone && !card.IsFaceUp && offered.Any<ActivateSetRequest>(activation => ReferenceEquals(activation.Zone, zone)))
        {
            yield return Commands.ActivateSet;
        }
    }
}
