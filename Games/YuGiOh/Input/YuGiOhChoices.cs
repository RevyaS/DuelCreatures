using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
    /// Position?": the two buttons over the zone the monster is summoned to.
    /// </summary>
    public override async Task<IReadOnlyList<T>?> TryChoose<T>(Choosing<T> question) => question switch
    {
        Choosing<CardName> names => (IReadOnlyList<T>)await cardName.Answer(names),
        Choosing<BattlePosition> { Purpose: BattlePositionQuestion asked } positions => (IReadOnlyList<T>?)await ChoosePosition(positions, asked),
        _ => null,
    };

    // Attack answers face-up Attack; Defense, face-up Defense (or face-down when that's the only Defense offered)
    private async Task<IReadOnlyList<BattlePosition>?> ChoosePosition(Choosing<BattlePosition> question, BattlePositionQuestion asked)
    {
        BattlePosition? Offered(BattlePosition position) => question.Offered.Contains(position) ? position : null;
        var attack = Offered(BattlePosition.FaceUpAttack);
        var defense = Offered(BattlePosition.FaceUpDefense) ?? Offered(BattlePosition.FaceDownDefense);
        if(attack is null && defense is null) return null;

        // A child of the zone, so it follows the zone wherever the board puts it
        var zone = (Godot.Control)input.ViewOf(asked.Zone);
        var buttons = input.PositionChoice.Instantiate<PositionChoice>();
        zone.AddChild(buttons);
        try
        {
            using var scope = input.Board.Scope().Hint(question.Prompt);
            return [ await buttons.Ask(zone, attack, defense) ];
        }
        finally
        {
            buttons.QueueFree();
        }
    }

    /// <summary>The prompts' wording, in one place.</summary>
    public static class Text
    {
        public static string Select(int minimum, int maximum) => minimum == maximum ? $"Select {maximum}" : $"Select {minimum}-{maximum}";
        public static string ChooseZones(string prompt, int minimum, int maximum) => $"{prompt} ({Select(minimum, maximum)}): tap to choose, then Confirm";
    }

    #region Choose
    /// <summary>
    /// On the board itself, for the strategies' own picks (a spell's zone, an Xyz Monster's zone). One: tap it. Several: tap zones to choose them (badges number them), tap a chosen one again to drop it, then Confirm.
    /// </summary>
    public static async Task<List<ICardSpace>> ChooseZones(YuGiOhInput input, IReadOnlyList<ICardSpace> candidates, int minimum, int maximum, string hint)
    {
        if(minimum == 1 && maximum == 1)
        {
            using var scope = input.Board.Scope().Zones(candidates).Hint(hint);
            return [ ((ZoneClicked)await scope.Next()).Zone ];
        }

        var chosen = new CardSelection<ICardSpace>(candidates, minimum, maximum);
        while(true)
        {
            using var scope = input.Board.Scope().Hint(Text.ChooseZones(hint, minimum, maximum));
            if(chosen.CanPickMore) scope.Zones(candidates.Where(zone => !chosen.IsPicked(zone)));
            foreach(var zone in chosen.Picks) scope.Cards(zone);
            scope.Numbered(chosen.Picks);
            if(chosen.CanConfirm) scope.Button(BoardButton.Confirm);

            switch(await scope.Next())
            {
                case ButtonPressed:
                    return chosen.Picks.ToList();
                case ZoneClicked { Zone: var zone }:
                    chosen.Toggle(zone);
                    break;
                case CardClicked { Zone: var zone }:
                    chosen.Toggle(zone);
                    break;
            }
        }
    }

    // Cards all on the field: by their zones, on the enlarged field. Anywhere else, or several places at once: the card
    // selection screen
    public override async Task<IReadOnlyList<CardBase>?> ChooseCards(Choosing<CardBase> question)
    {
        if(question.Offered.Count == 0) return [];

        var zones = question.Offered.Select(ZoneOnField).ToList();
        if(zones.All(zone => zone is not null))
        {
            var chosen = await input.Screens.FieldSelect.ChooseZones(zones.Cast<ICardSpace>().ToList(), question.Minimum, question.Maximum, question.Prompt, question.CanCancel);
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
