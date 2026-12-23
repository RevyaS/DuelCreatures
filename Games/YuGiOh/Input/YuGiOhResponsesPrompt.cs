using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Rules;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;
using ArC.CardGames.YuGiOh;

/// <summary>
/// YuGiOh's windows (chain responses, priority, a summon), on the swipe-up picker: one card per offered activation
/// (tapped, it shows that effect); swipe the one to activate up out of the row, Cancel to pass. While a chain is
/// building, its links are shown above, each card showing the effect it activated, to read without answering. A spell
/// played from the hand that could go to several zones then asks for the zone (tap it on the board). Above the prompt,
/// the opponent's field is enlarged to read what's being responded to; in the damage step, both fields.
/// </summary>
public sealed class YuGiOhResponsesPrompt(YuGiOhInput input)
{
    /// <summary>
    /// The prompt's title: what is about to happen, then the question. {0} and {1} are filled as each one says.
    /// "Your"/"Your opponent's" (<see cref="Yours"/>, <see cref="Theirs"/>) say whose card, phase or attack it is.
    /// </summary>
    public static class Text
    {
        /// <summary>{0}: whose ("Your"), {1}: the card whose effect is the newest chain link, {2}: its number.</summary>
        public static string Respond = "{0} {1} activated (Chain Link {2}). Respond?";
        /// <summary>{0}: whose ("Your"), {1}: the phase that is ending (e.g. "Main Phase 1").</summary>
        public static string PhaseEnding = "{0} {1} is ending. Activate an effect?";
        /// <summary>{0}: whose ("Your"), {1}: the attacking monster, {2}: what it attacks.</summary>
        public static string AttackDeclared = "{0} {1} attacks {2}. Activate an effect?";
        /// <summary>What a direct attack attacks, for <see cref="AttackDeclared"/>, by whom it hits.</summary>
        public static string YouDirectly = "you directly";
        public static string OpponentDirectly = "your opponent directly";
        /// <summary>{0}: whose ("Your"), {1}: the monster about to be summoned.</summary>
        public static string Summon = "{0} {1} is about to be summoned. Respond?";
        /// <summary>When nothing more is known about the moment.</summary>
        public static string Priority = "Activate an effect?";
        public static string Yours = "Your";
        public static string Theirs = "Your opponent's";
        public static string Zone = "Tap the zone to activate it in";
    }

    public async Task<Request> Answer(Offered offered, OpenWindow open)
    {
        var title = Title(open);

        // One card per activation; a spell from the hand once, whichever zones it could go to
        var options = new List<(CardBase Card, Request Request, ISkill? Skill)>();
        foreach(var activation in offered.Of<ActivateSkillRequest>()) options.Add((activation.Card, activation, activation.Skill));
        foreach(var set in offered.Of<ActivateSetRequest>()) if(set.Zone.Card is { } card) options.Add((card, set, null));
        foreach(var playable in offered.Of<PlayAbilityRequest>())
        {
            if(!options.Any(option => ReferenceEquals(option.Card, playable.Card) && option.Request is PlayAbilityRequest)) options.Add((playable.Card, playable, null));
        }
        if(options.Count == 0) return offered.Pass;

        (bool Picked, (CardBase Card, Request Request, ISkill? Skill) Chosen) answer;
        using(input.SwipeUp.ShowField(FieldToRead()))
        using(input.SwipeUp.ShowChain(input.Chain, link => input.ShowDetails(new CardDetail(link.Activation.Card) { Focus = link.Skill })))
        {
            answer = await input.SwipeUp.PickOne(title,
                options.Select(option => new SwipeUpOption<(CardBase Card, Request Request, ISkill? Skill)>(option.Card, option)).ToList(), canCancel: true,
                option => input.ShowDetails(new CardDetail(option.Card) { Focus = option.Skill }));
        }
        var (picked, chosen) = answer;
        if(!picked) return offered.Pass;
        if(chosen.Request is not PlayAbilityRequest play) return chosen.Request;

        // A spell from the hand: the zone, when it could go to several
        var plays = offered.Of<PlayAbilityRequest>().Where(candidate => ReferenceEquals(candidate.Card, play.Card)).ToList();
        if(plays.Count == 1) return plays[0];
        using var scope = input.Board.Scope().Zones(plays.Select(candidate => (ICardSpace)candidate.To).ToList()).Hint(Text.Zone);
        var zone = ((ZoneClicked)await scope.Next()).Zone;
        return plays.First(candidate => ReferenceEquals(candidate.To, zone));
    }

    // What is about to happen, as the window says
    private string Title(OpenWindow open)
    {
        if(ReferenceEquals(open.Window, YuGiOhWindows.Responses))
        {
            return input.Chain.LastOrDefault() is { } link
                ? string.Format(Text.Respond, Whose(link.Player), link.Activation.Card.Name, link.Number)
                : Text.Priority;
        }
        if(ReferenceEquals(open.Window, YuGiOhWindows.Summon))
        {
            return open.About is Request summon && summon.Cards.OfType<CardBase>().FirstOrDefault() is { } monster
                ? string.Format(Text.Summon, Whose(summon.Player), monster.Name)
                : Text.Priority;
        }
        // A priority window: after an attack declaration, or before the game moves on from a phase
        if(open.About is AttackRequest attack)
        {
            var target = attack.UnitTargets.FirstOrDefault() is { } unit ? unit.Card.Name
                : IsMine(attack.Player) ? Text.OpponentDirectly : Text.YouDirectly;
            return string.Format(Text.AttackDeclared, Whose(attack.Player), attack.Attacker.Card.Name, target);
        }
        var session = input.Session;
        return string.Format(Text.PhaseEnding, Whose(session.CurrentPlayer), PhaseLabel.Describe(session.CurrentPhase));
    }

    private bool IsMine(PlayerProfile player) => ReferenceEquals(input.Session.PlayAreaOf(player), input.PlayArea);
    private string Whose(PlayerProfile player) => IsMine(player) ? Text.Yours : Text.Theirs;

    // What the response is about: the opponent's field; in the damage step both, the battle being on both sides
    private IReadOnlyCollection<PlayAreaBase> FieldToRead() => input.Session.Actions.IsResolving<DamageStep>()
        ? [ input.OpponentPlayArea, input.PlayArea ]
        : [ input.OpponentPlayArea ];
}
