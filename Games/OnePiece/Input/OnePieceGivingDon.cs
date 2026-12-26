using System.Collections.Generic;
using System.Linq;
using ArC.CardGames;
using ArC.CardGames.Components;
using ArC.CardGames.OnePiece;
using ArC.CardGames.Setup;

/// <summary>
/// DON!! dropped together on the Leader or a Character. ArC gives one per request and asks for the next action after each,
/// so the rest are answered from here, one per question, until they're all given.
/// </summary>
public sealed class OnePieceGivingDon(OnePieceInput input)
{
    CardInPlay? to;
    int left;

    /// <summary>The player dropped <paramref name="count"/> on <paramref name="unit"/>: the first is <see cref="Next"/>'s.</summary>
    public void Start(CardInPlay unit, int count)
    {
        to = unit;
        left = count;
        // ArC gives the first active ones, whichever were dragged; they're all alike, so the row hides those, and they don't fly
        var active = ActiveDon().Take(count).ToList();
        foreach(var don in input.PlayArea.DonArea.Cards) Show(don, !active.ContainsSame(don));
    }

    /// <summary>The next DON!! to give among <paramref name="offered"/>; null when none is left to.</summary>
    public AttachDonRequest? Next(ActionChoice offered)
    {
        if(to is null) return null;
        if(left > 0 && offered.OfType<AttachDonRequest>().FirstOrDefault(give => give.Character.IsSame(to)) is { } next)
        {
            left--;
            return next;
        }
        to = null;
        // Any that couldn't be given after all are still in the row
        foreach(var don in input.PlayArea.DonArea.Cards) Show(don, true);
        return null;
    }

    private IEnumerable<CardBase> ActiveDon() => input.PlayArea.DonArea.VerticalCards;

    private void Show(CardBase don, bool shown)
    {
        if(input.ViewOf(input.PlayArea.DonArea).FindCardNode(don) is { } node) node.CurrentlyDragged = !shown;
    }
}
