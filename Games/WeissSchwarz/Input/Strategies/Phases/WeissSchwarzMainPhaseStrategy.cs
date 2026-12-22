using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ArC.CardGames.Actions;
using ArC.CardGames.Components;
using ArC.CardGames.Skills;
using ArC.CardGames.Rules;
using ArC.CardGames.WeissSchwarz;

/// <summary>
/// The main phase by touch, for the turn player: drag a character from the hand onto a stage position to play it
/// (**Play**, onto an occupied one too when ArC offers it); drag a character on the stage onto another position to move
/// it there (**Move**, the two swap); an event or an [ACT] from the card's details. Only what an offered request
/// (PlayUnitRequest, SwapCardsRequest, PlayAbilityRequest, ActivateSkillRequest) uses can be dragged, dropped or
/// pressed. Next Phase ends it.
/// </summary>
public sealed class WeissSchwarzMainPhaseStrategy(WeissSchwarzInput input, Offered offered)
{
    public static class Text
    {
        public static string Play = "Main Phase: drag a character onto the stage, or drag one on the stage to move it";
        public static readonly DropChoice PlayChoice = new("Play");
        public static readonly DropChoice Move = new("Move");
    }

    WeissSchwarzPlayArea PlayArea => input.PlayArea;

    public async Task<Request> Answer()
    {
        IGesture gesture;
        using(var scope = input.Board.Scope()
            .Drag(PlayArea.Hand, card => offered.Any<PlayUnitRequest>(play => ReferenceEquals(play.Card, card)))
            .Activatable((card, from, skill) => offered.CanActivate(card, from, skill) || PlaysOf(card, skill).Any())
            .Button(BoardButton.NextPhase)
            .Hint(Text.Play))
        {
            foreach(var position in PlayArea.StagePositions)
            {
                scope.Drop(position, card => DropChoices(card, position));
                if(!position.IsEmpty && Swaps().Any(swap => Has(swap, position))) scope.Drag(position, _ => true);
            }
            gesture = await scope.Next();
        }

        return gesture switch
        {
            ButtonPressed => offered.EndPhase,
            CardDropped { Card: var card, To: var to } drop when ReferenceEquals(drop.Choice, Text.PlayChoice)
                => offered.One<PlayUnitRequest>(play => ReferenceEquals(play.Card, card) && ReferenceEquals(play.To, to), "Playing"),
            CardDropped { From: StagePosition from, To: StagePosition to } drop when ReferenceEquals(drop.Choice, Text.Move)
                => Swaps().First(swap => Has(swap, from) && Has(swap, to)),
            SkillActivated { Card: var card, Skill: var skill } when PlaysOf(card, skill).FirstOrDefault() is { } play => play,
            SkillActivated activated => offered.Activation(activated.Card, activated.From, activated.Skill),
            var other => throw new InvalidOperationException($"{nameof(WeissSchwarzMainPhaseStrategy)} allowed {other} but doesn't handle it"),
        };
    }

    // Play from the hand onto the position, or move the character on another position there
    private IReadOnlyList<DropChoice> DropChoices(CardBase card, StagePosition position)
    {
        if(offered.Any<PlayUnitRequest>(play => ReferenceEquals(play.Card, card) && ReferenceEquals(play.To, position))) return [ Text.PlayChoice ];
        var from = PlayArea.StagePositions.FirstOrDefault(stage => ReferenceEquals(stage.InPlay?.Card, card));
        if(from is not null && !ReferenceEquals(from, position) && Swaps().Any(swap => Has(swap, from) && Has(swap, position))) return [ Text.Move ];
        return [];
    }

    private IEnumerable<SwapCardsRequest<WeissSchwarzCharacterCard>> Swaps() => offered.Of<SwapCardsRequest<WeissSchwarzCharacterCard>>();

    private static bool Has(SwapCardsRequest<WeissSchwarzCharacterCard> swap, StagePosition position)
        => ReferenceEquals(swap.First, position) || ReferenceEquals(swap.Second, position);

    // The offered plays of an event for this effect, pressed in its details
    private IEnumerable<PlayAbilityRequest> PlaysOf(CardBase card, ISkill skill)
        => offered.Of<PlayAbilityRequest>().Where(play => ReferenceEquals(play.Card, card) && (play.Effect is null || ReferenceEquals(play.Effect, skill)));
}
