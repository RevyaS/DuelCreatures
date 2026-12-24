using System;
using System.Collections.Generic;
using ArC.CardGames.Components;
using ArC.CardGames.Setup;

/// <summary>
/// Zones picked with a tap each, numbered; a tap on a picked one drops it, then OK. Exactly one: the tap answers, unless
/// <paramref name="confirmsOne"/>. One at most: a tap on another zone moves the pick.
/// </summary>
public sealed class ZonePickingStrategy(Choosing<ICardSpace> question, string prompt, bool confirmsOne = false) : PickingStrategy<ICardSpace>(question)
{
    public override string Prompt => prompt;
    public override IReadOnlyList<ICardSpace> Spaces => Question.Offered;
    public override bool AnswersOnPick => AsksExactlyOne && !confirmsOne;
    public override bool ShowsCount => !AsksExactlyOne;

    // Picked zones can always be tapped again to drop them; the others while there's room
    public override void Offer(InputScope scope)
        => scope.Zones(Picked.CanTakeAnother ? Question.Offered : Picked.Picks).Numbered(Picked.Picks);

    public override void Take(IGesture gesture)
    {
        if(gesture is not ZoneClicked { Zone: var zone }) throw new InvalidOperationException($"{nameof(ZonePickingStrategy)} offered no {gesture}");
        Picked.Take(zone);
    }
}
