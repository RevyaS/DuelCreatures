using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;
using ArC.CardGames.Skills;
using ArC.CardGames.YuGiOh;

/// <summary>
/// YuGiOh's own picks (YuGiOhInputProvider answers the rest with the shared prompts): cards on the field by their zones,
/// on the enlarged field (FieldSelectScreen); cards anywhere else, or from several places at once, on the card selection
/// screen (CardSelectScreen, tagged with where they are); zones on the board itself for the strategies' own picks.
/// </summary>
public sealed class YuGiOhChoices(YuGiOhInput input) : GameChoices
{
    readonly YuGiOhCardSelection cardSelection = new(input);
    readonly YuGiOhCardNameDeclaration cardName = new(input);

    /// <summary>
    /// "Declare 1 card name": a card per name on the card selection screen, with a name filter. "Attack or Defense
    /// Position?": the monster in each position on the card choice panel. A summon to pick (e.g. Cyberdark World's "Normal
    /// Summon 1 'Cyberdark' monster"): its monster on the card selection screen.
    /// </summary>
    public override async Task<IReadOnlyList<T>?> TryChoose<T>(Choosing<T> question) => question switch
    {
        Choosing<CardName> names => (IReadOnlyList<T>)await cardName.Answer(names),
        Choosing<BattlePosition> { Purpose: BattlePositionQuestion asked } positions => (IReadOnlyList<T>?)await ChoosePosition(positions, asked),
        Choosing<PlayUnitRequest> plays => (IReadOnlyList<T>)await ChoosePlays(plays),
        _ => null,
    };

    /// <summary>
    /// A Yes or No question from a card (e.g. Exosister Pax's "Special Summon it?", Cyberdark World's "Add 1 'Cyberdark'
    /// monster?"): the cards it's about on the card prompt screen, or the card asking when it names none. "Use this
    /// skill?" stays the swipe-up picker's.
    /// </summary>
    public override async Task<bool?> TryConfirm(Confirmation question)
    {
        if(question.Purpose is ActivateSkillRequest) return null;
        IReadOnlyList<CardBase> cards = question.Cards.Count > 0 ? question.Cards : question.Source is { } source ? [ source ] : [];
        if(cards.Count == 0) return null;
        return await input.ResolvingSkills.Asking(() => input.CardPrompt.Confirm(cards, question.Prompt, Text.Yes, Text.No));
    }

    // The summons by their monsters (one card per monster); a monster picked stands for its first offered summon
    private async Task<IReadOnlyList<PlayUnitRequest>> ChoosePlays(Choosing<PlayUnitRequest> question)
    {
        if(question.Offered.Count == 0) return [];
        var firsts = question.Offered.DistinctBy(play => (object)play.Card, ReferenceEqualityComparer.Instance).ToList();
        var picked = await cardSelection.Choose((question with { Offered = firsts }).ShownAs<CardBase>(play => play.Card));
        return picked.Select(card => firsts.First(play => ReferenceEquals(play.Card, card))).ToList();
    }

    // Attack: the monster upright; Defense: lying sideways, face up (or face down when that's the only Defense offered)
    private async Task<IReadOnlyList<BattlePosition>?> ChoosePosition(Choosing<BattlePosition> question, BattlePositionQuestion asked)
    {
        List<CardChoice<BattlePosition>> choices = [];
        if(question.Offered.Contains(BattlePosition.FaceUpAttack)) choices.Add(new(BattlePosition.FaceUpAttack, Text.Attack, FaceUp: true, Sideways: false));
        if(question.Offered.Contains(BattlePosition.FaceUpDefense)) choices.Add(new(BattlePosition.FaceUpDefense, Text.Defense, FaceUp: true, Sideways: true));
        else if(question.Offered.Contains(BattlePosition.FaceDownDefense)) choices.Add(new(BattlePosition.FaceDownDefense, Text.Defense, FaceUp: false, Sideways: true));
        if(choices.Count == 0) return null;

        var picked = await input.ResolvingSkills.Asking(() => input.CardChoice.Choose(asked.Monster, question.Prompt, choices, cancellable: false, Sleeve));
        return [ picked!.Value ];
    }

    /// <summary>The back a face-down card of the player's shows (their deck's sleeve).</summary>
    public DuelCreatures.Data.SleeveInfo? Sleeve => input.ViewOf(input.PlayArea.Deck).Sleeve;

    /// <summary>The prompts' wording, in one place.</summary>
    public static class Text
    {
        public static string Attack = "Attack";
        public static string Defense = "Defense";
        public static string Yes = "Yes";
        public static string No = "No";
    }

    #region Choose
    /// <summary>One zone, on the board itself, for a strategy's own pick (a spell's zone): tap it.</summary>
    public static async Task<ICardSpace> ChooseZone(YuGiOhInput input, IReadOnlyList<ICardSpace> candidates, string hint)
    {
        using var scope = input.Board.Scope().Zones(candidates).Hint(hint);
        return ((ZoneClicked)await scope.Next()).Zone;
    }

    // Cards all on the field: by their zones, on the enlarged field. Anywhere else, or several places at once: the card
    // selection screen
    public override async Task<IReadOnlyList<CardBase>?> ChooseCards(Choosing<CardBase> question)
    {
        if(question.Offered.Count == 0) return [];

        if(question.Offered.All(card => ZoneOnField(card) is not null))
        {
            var chosen = await input.Screens.FieldSelect.ChooseZones(question.ShownAs(card => ZoneOnField(card)!));
            return chosen.Select(zone => ZoneSnapshot.Of(zone).Cards.Single().Card).ToList();
        }
        return await cardSelection.Choose(question);
    }

    // The monster, spell or trap zone (either player's) holding the card, if it's on the field
    private ICardSpace? ZoneOnField(CardBase card)
        => new[] { input.PlayArea, input.OpponentPlayArea }
            .SelectMany(area => area.MonsterZones.Cast<ICardSpace>().Concat(area.ExtraMonsterZones).Concat(area.SpellAndTrapZones).Append(area.FieldZone))
            .FirstOrDefault(zone => ZoneSnapshot.Of(zone).Cards.Any(shown => ReferenceEquals(shown.Card, card)));

    #endregion
}
